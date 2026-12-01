# シーシュポスの石 | THE STONE OF SISYPHUS

**Unity / C# で制作した2Dアクションゲーム（Sisyphus2D）**

落下する多様な形状のブロックを足場として利用し、上へ上へと登るゲームです。高さが上がるほど特殊なブロックが増え、移動・ジャンプ・足場の使い方が試されます。作品名は「シーシュポスの石」（繁體中文：**西西弗斯的石頭**）です。

## ゲームの特徴

- **ブロックを利用した垂直方向の攻略：** 正方形、長方形、台形、三角形、円形などの足場を利用して高所を目指します。
- **特殊ブロック：** 時限固定・反発・回転・爆弾・移動・位相・磁力・斥力など、異なる挙動を持つブロックが登場します。
- **2種類のモード：** 自由に操作や調整を試せるテストモードと、**300m到達**を目指すチャレンジモード。チャレンジでは50mごとに休憩・強化の機会があります。
- **育成・調整：** ジャンプ力、空中制御、落下速度などの能力成長と、難易度に応じたブロック出現比率を実装しています。
- **ビジュアル・UI：** PixelLab由来のアニメーション、背景、NPC、休憩台の装飾、英語・日本語・繁體中文への表示切替に対応しています。

## 開発環境

- Unity **6000.0.61f1**
- C#
- Universal Render Pipeline **17.0.4**（2D）
- Input System **1.14.2**

## Unityでの起動

1. Unity Hubからこのプロジェクトを開きます。
2. `Assets/Sisyphus2D/Scenes/Sisyphus_100m.unity` を開いて Play します。
3. タイトル画面で **START** を選び、テスト／チャレンジのモードを選択します。

移動は **A / D または左右キー**、ジャンプは **Space / W / 上キー**、降下操作は **S / 下キー**、足場の削除は **C**、一時停止は **Esc** です。モードや能力によって挙動が変わります。

## 構成

| ディレクトリ | 内容 |
| --- | --- |
| `Assets/Sisyphus2D/Runtime/` | ゲーム進行、操作、ブロック、能力、NPC、UI |
| `Assets/Sisyphus2D/Editor/` | 開発・インポート用のEditorツール |
| `Assets/Sisyphus2D/Resources/` | タイトル画像、キャラクターアニメーション、背景、足場素材 |
| `Assets/Sisyphus2D/Tests/` | 自動テスト |
| `docs/` | 技術・デザイン上の開発資料 |

**GitHubでの開発用リポジトリ名は `Sisyphus2D` のまま維持**し、ゲームの対外的な作品名と区別しています。

---

**English:** *The Stone of Sisyphus* is a Unity/C# 2D vertical-climbing game built around falling blocks, special platform effects, character abilities, and a 300m challenge. The game includes Japanese, English and Traditional Chinese UI.
