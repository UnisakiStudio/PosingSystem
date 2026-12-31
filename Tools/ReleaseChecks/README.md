# ポーズと生成ファイルの公開前試験

Unity の EditMode で通常のリリース試験に次のフィルターを加える。検証用プロジェクトのテストアセンブリにこのリポジトリの Assets/PosingSystemTests を配置する。

- `ReleaseCheck_VR` で旧コントローラーの選択番号を残し、中腰、座り、仰向け、うつ伏せの間の移動を60・90fpsで調べる。14件で192経路と境目の12経路を検査する。立ち上がる高さを超えた入力は別に計測する。
- `Compiler_VR0` で同じ姿勢での選び直しと保存済みコントローラーの再生成を調べる。
- `InvalidSaveRoot_` で保存と移動を中断した後の参照、復旧後の再試行を調べる。

## 保存先が空になる条件

リポジトリ直下から PowerShell 7.2 以降で次を実行する。自分で内容を確認したパッケージを指定する。

```powershell
pwsh -NoProfile -File Tools/ReleaseChecks/SavePath/Check.ps1 -Package Packages/jp.unisakistudio.posingsystem
if ($LASTEXITCODE -ne 0) { throw '保存先試験に合格しませんでした。' }
```

保存先を決めてから書き込むまでの製品コードを Roslyn で抽出し、テスト用の AssetDatabase と組み合わせてメモリ上で実行する。通常名と空欄名では有効なパスに1回だけ書き込み、フォルダー作成の失敗と空のパスでは書き込みを中断する。新規作成と初回保存時の移動を合わせて8件が合格すると終了コード0を返す。失敗は1、試験の欠落やコードの抽出失敗は2を返す。
