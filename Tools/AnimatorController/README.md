# AnimatorControllerのコード定義・検証

仕様・要件・測定結果は `docs/animator-controller-master.md`、現行全レイヤーの記録は `docs/animator-controller-reference.md`。

製品のC#生成器はUnity Editorで動作する。ここにあるPythonは開発・移行用で、製品利用者には不要。Python 3.10とPyYAMLが必要。環境へ自動インストールはしない。

## 基準テンプレートを更新する場合

1. `Packages/jp.unisakistudio.posingsystem/Resources/PosingSystem_Locomotion.controller` の変更をレビューする。
2. リポジトリ直下から次のコマンドでC#定義と参照付録を更新する。
3. 基準SHA-256と個数を固定するPythonテストの期待値を、変更理由とともに更新する。未知のフィールド・SDK型を無条件に許可しない。
4. 等価性、保存、選択、固定、同期、NDMF統合、既存回帰試験を実行する。

```powershell
python Tools/AnimatorController/export_definition.py --template Packages/jp.unisakistudio.posingsystem/Resources/PosingSystem_Locomotion.controller --output Packages/jp.unisakistudio.posingsystem/Editor/PosingSystemControllerDefinition.Generated.cs
python Tools/AnimatorController/export_specification.py
python -m unittest discover -s Tools/AnimatorController -p 'test_*.py' -v
```

生成内容を変更せず確認する場合は最初のコマンドに `--check` を付ける。自動生成定義への直接編集ではなく、固定Group判定は `PosingSystemControllerOptimization.cs`、ポーズ生成後のデスクトップ再生短縮は `PosingSystemDesktopSelection.cs` へ記述する。

## 配布前の検査

UnityでAnimatorを編集するときは、できる限りUnityのAPIを使う。テキストを直接変更した場合も、保存されたファイルとUnityが読み込んだ結果の両方を調べる。

~~~powershell
python -m unittest discover -s Tools/AnimatorController -p test_check_unity_yaml.py
python Tools/AnimatorController/check_unity_yaml.py
~~~

引数を省略すると共通パッケージを検査する。他の商品も調べる場合は、展開したパッケージのディレクトリを引数に並べる。YAMLの構文、キーとオブジェクトIDの重複、Controller内の参照、頭の固定解除の3条件、指の初期化クリップの同梱を検査する。release.yml では静的検査で失敗すると配布処理が止まる。

Unityの試験は配布予定のパッケージを入れた検証用プロジェクトで実行する。下記の検査は run-tests.ps1 の既定の対象にも含まれる。対象を指定して試験を分割する場合は基本試験のフィルターにも加え、結果XMLで26件すべてが実行され合格したか確認する。

- ControllerImportTests でレイヤー、状態、遷移の参照と順序、モーションの欠落を確認する。
- HeadTrackingReleaseTests でVRとデスクトップの起立、設定オフ、寝返り用解除を個別に試し、統合後に手動固定が保たれるかも調べる。
- FingerGestureInitializationTests で「ジェスチャー無効」の初期化と保存値の書き戻しの順序を確認する。

- PoseTransitions_ で、起立と旧ポーズ解除の重なり、座り・寝姿勢の解除、固定中のショートカット、うつ伏せ固定の入口、仰向けとうつ伏せの直接切り替え、左右移動中のジャンプ、高さの境目での同期番号と本人の再生を確認する。最後の姿勢に加え、切り替えの途中で別の姿勢が再生されないかも検査する。

## Unity試験

この開発プロジェクト用の `run-tests.ps1` は、既にUnityが起動していれば試験の起動を中止し、出力の上書きも拒否する。実行前にTemp/Library内の危険なリンクを検査する。起動中のバッチUnityに対してC#・Assets・Packagesを編集しない。

```powershell
./Tools/AnimatorController/run-tests.ps1 -Run unique-run-name -Filter 'PosingSystemControllerCompilerTests|PosingSystemControllerSelectionTests|Compiler_'
```

Unity 2022.3.22f1とホストPythonの場所はスクリプト内のこのPC用設定。別PCではその場所を明示的に変更する。`-Filter jp.unisakistudio.posingsystemeditor.tests` は既存の回帰試験も対象とし、専用試験より時間がかかる。XMLの完了結果を判定し、ログが進行しただけで成功にしない。

比較コピーのUnityメニューは `Tools > ゆにさきスタジオ > 実験 > 選択アバターの最適化比較コピーを作成`。元アバターとアップロードIDを保護し、比較コピーをコード生成した共通Controllerでプレビルドする。比較コピーを保存し、通常どおりビルドして使用する。設定を変えて再プレビルドすると、元の条件への復元と再最適化を行う。元アバターは従来方式の比較・復帰先として保持する。通常ビルドへの一括切替は行わない。

1評価版は別メニュー `Tools > ゆにさきスタジオ > 実験 > 選択アバターの1評価版比較コピーを作成`。通常デスクトップの再生だけを直接選択し、公開Group/Type/同期の経路を維持する。`PosingSystemOneFrameSelection.cs` が復元と生成を担当し、前回3評価版の条件展開は重ねない。未知のUpright、閾値境界、VR、寝姿勢等は従来経路を使う。適用範囲と比較結果は `docs/animator-controller-one-frame-investigation.md` を参照。

1評価版の専用テストは `-Filter 'Compiler_ONE|PosingSystemOneFramePrimitiveTests'`、全回帰は `-Filter 'PosingSystem|AvatarHeightMeasurementTests'`。専用テストは実Motion・SDK制御・同期・保存再生成・NDMF・容量/CPUを分けて検証する。実行中にPackagesを編集しない。

## 開発コピーと正本

本開発プロジェクトの6商品Packagesは実体コピー。VPM正本へ自動同期しない。反映前に、差分対象の正本が他の作業で変わっていないかハッシュを照合する。

`recover_package_sources.py` は2026-10-27の復旧専用記録であり、通常の同期・更新には使用しない。復旧は完了済み。Temp/Libraryへ生きたJunctionやsymlinkを退避しない。詳細は `docs/package-source-recovery-2026-10-27.md`。
