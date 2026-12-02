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
[h1]RePrint Fixed / 刷新打印舱 fixed[/h1]
A fixed and extended fork of [url=https://steamcommunity.com/sharedfiles/filedetails/?id=3615308766]RePrint[/url]. Reroll Printing Pod cards, choose which slots are Duplicants or items, and pick the exact care package you want.
[i]中文说明在下方。[/i]

[h2]Features[/h2]
[list]
[*][b]Reshuffle[/b]: every Duplicant and Care Package card has its own reshuffle button. [b]Reshuffle All[/b], next to the Print button, rerolls every card at once and keeps each card's chosen model and interest.
[*][b]Standard / Bionic picker works[/b] on Printing Pod Duplicant cards. Needs the Bionic Booster Pack.
[*][b]Choose your 4 slots[/b]: click [i]Switch to Item[/i] or [i]Switch to Duplicant[/i] above a card to change that slot. The layout is saved and used every time the Printing Pod opens.
[*][b]Pick a specific care package[/b]: click the ▼ next to a Care Package card's reshuffle button and choose from every package that is currently available (same unlock rules as random rolls). [i]Random[/i] rolls a new one. No more endless rerolling.
[*][b]Bionic interests get the matching booster[/b]: vanilla has no starting booster for Research, Hauling, Tidying and Piloting, so a Bionic with one of these interests got a random booster instead (for example Piloting gave Digging). Fixed on both the Printing Pod and the new-game screen.
[*][b]Reject All[/b] skips the confirmation dialog.
[/list]

[h2]Notes[/h2]
[list]
[*]Rerolled Duplicants are generated like starting Duplicants, the same as in the original RePrint. Mods that change starting Duplicants also apply to rerolls.
[*]Do not enable this together with the original RePrint.
[*]Save-safe: writes nothing to your save. You can add or remove it at any time.
[*]Languages: English, 简体中文, 한국어, Русский, Українська.
[/list]

[hr][/hr]

[h2]功能[/h2]
[list]
[*][b]刷新[/b]：每张复制人卡和补给包卡都有自己的刷新按钮。打印按钮旁边的[b]全部刷新[/b]可以一次刷新所有卡，并保留每张卡已选的类型和兴趣。
[*][b]修复：打印舱上选择普通复制人或仿生人现在有效[/b]。需要仿生增强包 DLC。
[*][b]4 个栏位自由设置[/b]：点卡片上方的「切换为物品」或「切换为复制人」即可更改这一栏。设置会被保存，以后每次打开打印舱都按这个布局。
[*][b]直接选择补给包[/b]：点补给包卡刷新按钮旁边的 ▼，从当前所有可用的补给包中选一个（解锁条件和随机刷新相同）。选「随机」则重新随机一个。不用再一直刷新了。
[*][b]仿生人的兴趣对应正确的增幅芯片[/b]：原版的研究、供应（搬运）、整理和驾驶没有对应的初始芯片，选了这些兴趣的仿生人会随机拿到一个芯片（比如驾驶给挖掘）。打印舱和开局选人界面都已修复。
[*][b]全部拒绝[/b]时跳过确认框。
[/list]

[h2]说明[/h2]
[list]
[*]刷新出来的复制人按开局复制人的方式生成，和原版 RePrint 一样。修改开局复制人的模组对刷新也有效。
[*]请不要和原版 RePrint 同时启用。
[*]存档安全：不会往存档里写任何数据，可以随时添加或移除。
[*]语言：English、简体中文、한국어、Русский、Українська。
[/list]

Source / 源码：[url=https://github.com/Bye-legumes/RePrintFixed]GitHub[/url]
```
