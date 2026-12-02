# Publishing to Steam Workshop / 发布到创意工坊

1. Build / 编译: `dotnet build src/RePrintFixed.csproj -c Release`
2. Open Steam → Library → Tools → **Oxygen Not Included Uploader**. Run it.
   打开 Steam → 库 → 工具 → **Oxygen Not Included Uploader**，然后运行。
3. Click **New** (first time) or select the existing item (updates). / 首次点 **New**，更新时选择已有条目。
4. Title / 标题: `RePrint Fixed (刷新打印舱 fixed)`
5. Description / 描述: paste the BBCode below. / 粘贴下面的 BBCode。
6. Content folder / 内容文件夹: `<repo>\dist\RePrintFixed`
7. Preview image / 预览图: `<repo>\mod\preview.png` (< 1 MB)
8. **Publish**. Then set visibility on the Workshop page. / 点 **Publish**，然后在创意工坊页面设置可见性。

When updating, bump the version in **both** `mod/mod_info.yaml` and `src/RePrintFixed.csproj`.
更新时，**两处**都要改版本号：`mod/mod_info.yaml` 和 `src/RePrintFixed.csproj`。

## Description (BBCode)

```
[h1]RePrint Fixed (刷新打印舱 fixed)[/h1]
A fixed fork of [url=https://steamcommunity.com/sharedfiles/filedetails/?id=3615308766]RePrint[/url].

[h2]Features[/h2]
[list]
[*]Reshuffle any Duplicant or Care Package card, or everything at once with [b]Reshuffle All[/b].
[*][b]Standard / Bionic picker now works[/b] on Printing Pod Duplicant cards (Bionic Booster Pack).
[*][b]Choose the 4 slots yourself[/b]: click [i]Switch to Item[/i] / [i]Switch to Duplicant[/i] above any card. The layout is remembered.
[*][b]Pick a specific care package[/b] from a list on each Care Package card. No more endless rerolling.
[*][b]Bionic interests get the matching booster[/b] (vanilla gives Research, Hauling, Tidying and Piloting Bionics a random booster).
[*]Reject skips the confirmation dialog.
[*]English, 简体中文, 한국어, Русский, Українська.
[/list]

[h2]功能[/h2]
[list]
[*]每张复制人卡和物品卡都能单独刷新，也可以点[b]全部刷新[/b]一次刷新所有卡。
[*][b]修复：选择普通复制人或仿生人现在有效[/b]（仿生增强包）。
[*][b]4 个栏位都可以自由设置[/b]：点卡片上方的「切换为物品」或「切换为复制人」。设置会被保存。
[*][b]补给包可以直接从列表里选[/b]，不用一直刷新。
[*][b]仿生人选的兴趣能拿到对应的增幅芯片[/b]（原版选研究、搬运、整理或驾驶会随机给一个芯片）。
[*]拒绝时跳过确认框。
[/list]

Save-safe: adds nothing to save files. Safe to add or remove at any time.
存档安全：不会往存档里写任何数据，可以随时添加或移除。

[url=https://github.com/Bye-legumes/RePrintFixed]GitHub[/url]
```
