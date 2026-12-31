提督業も忙しい！ (KanColleViewer)
--

[![Release](https://img.shields.io/github/release/donaco/KanColleViewer.svg?style=flat-square)](https://github.com/donaco/KanColleViewer/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/donaco/KanColleViewer/latest/total.svg?style=flat-square)](https://github.com/donaco/KanColleViewer/releases/latest)
[![NuGet (KanColleWrapper)](https://img.shields.io/nuget/v/KanColleWrapper.svg?style=flat-square)](https://www.nuget.org/packages/KanColleWrapper/)
[![License](https://img.shields.io/github/license/donaco/KanColleViewer.svg?style=flat-square)](https://github.com/donaco/KanColleViewer/blob/develop/LICENSE.txt)

提督業も忙しい！ (KanColleViewer) は、DMM.com が配信しているブラウザゲーム「艦隊これくしょん ～艦これ～」をより遊びやすくするためのツールです。
本リポジトリは [Grabacr07/KanColleViewer](https://github.com/Grabacr07/KanColleViewer) の近代改修版です。
原作者や公式プロジェクトによる承認は受けていません。

詳しくは、[特設ページ](https://dona-co.art/?page_id=3534) [(WebArchive)](https://web.archive.org/web/20250122055413/http://grabacr.net/kancolleviewer) をご覧ください。  
ダウンロードは、[Github - 最新リリース](https://github.com/donaco/KanColleViewer/releases/latest) からどうぞ。


### このプロジェクトについて
Microsoft Edge WebView2 を使った内蔵ブラウザーで艦これを表示し、通信内容をキャプチャしています。
**当然ですが、通信内容の変更や、DMM/艦これのサーバーに対する情報の送信等 (マクロ・チート行為) は一切行っていません。**

### 主な機能
* 高速修復材や高速建造材、戦果 のリアルタイム表示
* 所属している艦娘の数、保有している装備の数のリアルタイム表示
* 艦隊と、艦隊に属する艦娘の一覧表示
* 装備と、それぞれを装備している艦娘の一覧表示
* 航空隊と、それぞれを配備している海域の一覧表示
* コンディションが回復し艦隊が出撃可能になったタイミングでのトースト通知
* 入渠ドック・建造ドックの使用状況と、整備・建造終了時のトースト通知
* 現在遂行中の任務の一覧表示と、残っているデイリー/ウィークリー/マンスリー任務の一覧表示
* 遠征の状況と、終了時のトースト通知
* スクリーンショット保存
* ミュート、音量調整、音量表示
* テーマ変更

### 動作環境
* Windows 11
* Windows 10 (非推奨)
* [Microsoft Edge WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)

※ Windows 10 では JSON データの自動更新は利用できません。最新のデータは、アプリのVerUPで反映されます。

標準プラグインと必要なDLLは同梱されていますが、
環境によっては WebView2 Runtime のインストールが必要です。
現在、艦これ本体のセキュア化に伴い暫定対応しています。  
未検証の通信内容も多く、意図しない挙動となる可能性があることにご注意ください。


### 開発環境・言語
C# + WPF で開発しています。  
GitHub Copilot を使用しています。  
開発環境は Windows 11 Pro + Visual Studio 2026 + Adobe Creative Cloud です。


### ライセンス
MIT ライセンスの下で公開する、オープンソース / フリーソフトウェアです。
* [The MIT License (MIT)](LICENSE.txt)


### 使用ライブラリ
以下のライブラリを使用しています。

#### [Newtonsoft.Json](https://www.newtonsoft.com/json)
> Newtonsoft.Json  
> ver 13.0.4 (2025/9/16)
>
> created James Newton-King 
* **用途 :** JSON デシリアライズ
* **ライセンス :** The MIT License (MIT)
* **ライセンス全文 :** [licenses/Newtonsoft.Json.txt](licenses/Newtonsoft.Json.txt)

#### [.NET Core Audio APIs (archived source)](https://github.com/dorba/netcoreaudio)
> The MIT License (MIT)
>
> Copyright (c) 2011 Vannatech
* **用途 :** 音量操作
* **ライセンス :** The MIT License (MIT)
* **ライセンス全文 :** [licenses/NETCoreAudioAPIs.txt](licenses/NETCoreAudioAPIs.txt)

#### [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/)
* **用途 :** 内蔵 Web ブラウザー
* **ライセンス :** The 3-Clause BSD License
* **ライセンス全文 :** [licenses/Microsoft.Web.WebView2.txt](licenses/Microsoft.Web.WebView2.txt)

#### [System.Reactive](https://github.com/dotnet/reactive)
* **用途 :** 非同期処理
* **ライセンス :** The MIT License (MIT)
* **ライセンス全文 :** [licenses/System.Reactive.txt](licenses/System.Reactive.txt)

#### [CommunityToolkit.Mvvm](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.2)
* **用途 :** MVVM パターンの実装
* **ライセンス :** The MIT License (MIT)
* **ライセンス全文 :** [licenses/CommunityToolkit.Mvvm.txt](licenses/CommunityToolkit.Mvvm.txt)
* **第三者通知 :** [licenses/CommunityToolkit.Mvvm.ThirdPartyNotices.txt](licenses/CommunityToolkit.Mvvm.ThirdPartyNotices.txt)

#### [Microsoft.Xaml.Behaviors.Wpf](https://www.nuget.org/packages/Microsoft.Xaml.Behaviors.Wpf/1.1.161)
* **用途 :** WPF のビヘイビアー
* **ライセンス :** The MIT License (MIT)
* **ライセンス全文 :** [licenses/Microsoft.Xaml.Behaviors.Wpf.txt](licenses/Microsoft.Xaml.Behaviors.Wpf.txt)

#### [System.ComponentModel.Composition](https://www.nuget.org/packages/System.ComponentModel.Composition/11.0.1)
* **用途 :** MEF によるプラグインの読み込み
* **ライセンス :** The MIT License (MIT)
* **ライセンス全文 :** [licenses/System.ComponentModel.Composition.txt](licenses/System.ComponentModel.Composition.txt)
* **第三者通知 :** [licenses/System.ComponentModel.Composition.ThirdPartyNotices.txt](licenses/System.ComponentModel.Composition.ThirdPartyNotices.txt)

#### [Silverlight/WPF Data Visualization](https://dlaa.me/blog/post/9999344)
* **用途 :** MaterialChart プラグインのグラフ表示
* **著作権表示 :** © Microsoft Corporation. All rights reserved.
* **ライセンス :** Microsoft Public License (Ms-PL)
* **ライセンス全文 :** [licenses/WpfToolkit.Ms-PL.txt](licenses/WpfToolkit.Ms-PL.txt)
* **配布元の保存版 :** [Internet Archive](https://web.archive.org/web/20160405054718id_/http://dlaa.me/Samples/SilverlightWpfDataVisualization/SilverlightWpfDataVisualization.zip) の `Binaries/WPF4` に含まれる DLL と一致します。

#### [InternalReservedAttributeGenerator](https://www.nuget.org/packages/InternalReservedAttributeGenerator/0.1.2)
* **用途 :** ビルド時の C# ソース生成
* **ライセンス :** The MIT License (MIT)
* **ライセンス全文 :** [InternalReservedAttributeGenerator のライセンス](https://github.com/ufcpp/InternalReservedAttributeGenerator/blob/master/LICENSE)

#### [Microsoft.WindowsAppSDK.Foundation](https://www.nuget.org/packages/Microsoft.WindowsAppSDK.Foundation/2.7.2)
* **用途 :** Windows App SDK の通知機能など
* **ライセンス :** Microsoft Windows App SDK 使用許諾条項
* **ライセンス全文 :** [パッケージの使用許諾条項](https://www.nuget.org/packages/Microsoft.WindowsAppSDK.Foundation/2.7.2/License)

#### [Microsoft.WindowsAppSDK.Runtime](https://www.nuget.org/packages/Microsoft.WindowsAppSDK.Runtime/1.8.250907003)
* **用途 :** Windows App SDK のランタイム部品
* **ライセンス :** Microsoft Windows App SDK 使用許諾条項
* **ライセンス全文 :** [パッケージの使用許諾条項](https://www.nuget.org/packages/Microsoft.WindowsAppSDK.Runtime/1.8.250907003/License)

