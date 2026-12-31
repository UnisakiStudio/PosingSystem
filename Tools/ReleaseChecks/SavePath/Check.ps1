#Requires -Version 7.2
param(
    [Parameter(Mandatory)][string]$Package,
    [string]$Report,
    [switch]$CompareGuard
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Get-OnlyNode($Nodes, [string]$Label) {
    if (@($Nodes).Count -ne 1) { throw "Expected exactly one $Label" }
    @($Nodes)[0]
}

function Get-SourceMethod($Class, $Method) {
    $members = $script:methods | Where-Object {
        $_.Parent.Identifier.ValueText -ceq $Class -and $_.Identifier.ValueText -ceq $Method
    }
    Get-OnlyNode @($members) "$Class.$Method"
}

function Get-CallNode($Method, $Name) {
    $found = $Method.DescendantNodes() | Where-Object {
        $_.Kind() -eq 'InvocationExpression' -and $_.Expression.ToString() -ceq $Name
    }
    Get-OnlyNode @($found) "$($Method.Identifier.ValueText) / $Name"
}

# Extract the actual statements from a path assignment through its first use.
# Reject unknown control flow rather than silently dropping a validation branch.
function Get-SaveSegment($Method, [bool]$Move) {
    $producer = if ($Move) { 'PosingSystemGeneratedControllers.NewPath' } else { 'NewPath' }
    $writer = if ($Move) { 'AssetDatabase.MoveAsset' } else { 'AssetDatabase.CreateAsset' }
    $start = Get-CallNode $Method $producer
    $write = Get-CallNode $Method $writer
    $declaration = Get-OnlyNode @($start.Ancestors() | Where-Object { $_.Kind() -eq 'LocalDeclarationStatement' }) 'path declaration'
    $name = $declaration.Declaration.Variables[0].Identifier.ValueText
    $end = $write.Parent
    if ($Move) {
        $end = Get-OnlyNode @($write.Ancestors() | Where-Object { $_.Kind() -eq 'LocalDeclarationStatement' }) 'move statement'
        if ($end.Parent -ne $declaration.Parent) { throw 'Unexpected move control flow' }
        $close = ''
    } else {
        $block = $end.Parent
        if ($end.Kind() -ne 'ExpressionStatement' -or $block.Kind() -ne 'Block' -or
            $block.Parent.Kind() -ne 'IfStatement' -or $block.Parent.Condition.ToString() -cne 'isNew' -or
            $block.Parent.Parent.Parent.Kind() -ne 'TryStatement' -or
            $block.Parent.Parent.Parent.Parent -ne $declaration.Parent) { throw 'Unexpected commit control flow' }
        $close = '} } finally { }'
    }
    if ($end.SpanStart -lt $declaration.Span.End -or $write.ArgumentList.Arguments.Count -ne 2 -or
        $write.ArgumentList.Arguments[1].Expression.ToString() -cne $name) { throw "Unsupported $writer argument" }
    $text = $Method.ToString()
    $next = $declaration.Span.End
    $body = $text.Substring($next - $Method.SpanStart, $end.Span.End - $next)
    $guard = if ($Move) { "if (string.IsNullOrWhiteSpace($name)) continue;" }
             else { "if (string.IsNullOrWhiteSpace($name)) throw new InvalidOperationException();" }
    [pscustomobject]@{
        actual = $declaration.ToString() + $body + $close
        comparison = $declaration.ToString() + [Environment]::NewLine + $guard + $body + $close
    }
}

$result = [ordered]@{ status='ERROR'; package=$null; sources=[ordered]@{}; cases=@() }
$code = 2
try {
    $root = (Resolve-Path -LiteralPath $Package).ProviderPath
    $manifest = Get-Content -LiteralPath (Join-Path $root 'package.json') -Raw | ConvertFrom-Json
    if ($manifest.name -cne 'jp.unisakistudio.posingsystem') { throw 'Expected a PosingSystem package directory' }
    $result.package = "$($manifest.name)@$($manifest.version)"
    $options = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithPreprocessorSymbols(
        [string[]]@('NDMF','MODULAR_AVATAR','UNITY_EDITOR_WIN','UNITY_EDITOR'))
    $script:methods = foreach ($file in 'PosingSystemGeneratedControllers.cs','PosingSystemGeneratedCleanup.cs','PosingSystemEditor.cs') {
        $path = Join-Path $root "Editor/$file"
        $text = [IO.File]::ReadAllText($path)
        $result.sources[$file] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text, $options)
        if ($tree.GetRoot().ContainsDiagnostics) {
            $errors = @($tree.GetDiagnostics() | Where-Object { $_.Severity -eq 'Error' })
            if ($errors.Count) { throw "C# parse failure in $file" }
        }
        $tree.GetRoot().DescendantNodes() | Where-Object { $_.Kind() -eq 'MethodDeclaration' }
    }
    $commit = Get-SaveSegment (Get-SourceMethod Session Commit) $false
    $move = Get-SaveSegment (Get-SourceMethod PosingSystemGeneratedCleanup UpdateSavedOwner) $true
    $new = Get-SourceMethod PosingSystemGeneratedControllers NewPath
    $ensure = Get-SourceMethod PosingSystemEditor EnsureAssetFolderExists
    $sanitize = Get-SourceMethod PosingSystemEditor SanitizeAssetFileName
    $template = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Probe.cs.txt') -Raw
    $variants = @('actual')
    if ($CompareGuard) { $variants += 'comparison' }
    foreach ($variant in $variants) {
        $scope = 'SaveTest_' + [Guid]::NewGuid().ToString('N')
        $source = $template.Replace('SCOPE', $scope).Replace('/*NEW_PATH*/',$new.ToString()).Replace(
            '/*ENSURE*/',$ensure.ToString()).Replace('/*SANITIZE*/',$sanitize.ToString()).Replace(
            '/*COMMIT*/',$commit.$variant).Replace('/*MOVE*/',$move.$variant)
        $types = Add-Type -TypeDefinition $source -PassThru
        $probe = Get-OnlyNode @($types | Where-Object { $_.FullName -ceq "$scope.Probe" }) 'compiled probe'
        $cases = @(foreach ($op in 'Create','Move') {
            foreach ($case in 'Normal','EmptyName','FolderFailure','EmptyPath') { $probe::Run($op,$case) }
        })
        if ($cases.Count -ne 8 -or @($cases | Where-Object { !$_.Exercised }).Count) {
            throw "Incomplete $variant execution"
        }
        if ($variant -eq 'actual') { $result.cases = $cases }
        else { $result.comparison = $cases }
    }
    $result.failed = @($result.cases | Where-Object { !$_.Passed }).Count
    if ($CompareGuard -and @($result.comparison | Where-Object { !$_.Passed }).Count) {
        throw 'In-memory comparison did not pass'
    }
    if ($result.failed) { $result.status='FAIL'; $code=1 }
    else { $result.status='PASS'; $code=0 }
} catch {
    $result.error = $_.Exception.Message
}
$json = $result | ConvertTo-Json -Depth 6
if ($Report) {
    try {
        $file = [IO.Path]::GetFullPath($Report, (Get-Location).ProviderPath)
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
        [IO.File]::WriteAllText($file, $json + [Environment]::NewLine)
    } catch {
        [Console]::Error.WriteLine($_.Exception.Message)
        exit 2
    }
}
$json
exit $code
