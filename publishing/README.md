# Rebirth 发布工作区

当前版本为 v0.7.0。默认公开更新[创意工坊原条目](https://steamcommunity.com/sharedfiles/filedetails/?id=3840381989)，保留现有标题、封面和 `mod_id.txt`。发布要求见项目根目录 `AGENTS.md`。

- 正式版 v0.111.1 与 public-beta v0.115.0 均已完成单人和本机双人测试。双分支实测范围、模拟补丁号与异常路径见[验证记录](../docs/验证记录.md)。
- 唯一前置为 [JmcModLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3747526103) 1.10.0 或更高兼容版本。QuickSL 可选。
- `workshop.json` 只含发布选项、依赖和更新记录。保留 `title` 和 `description` 缺省，工作区不要放 `description.txt`，以免覆盖语言版本。`content/` 仅放正式版模组、语录和使用及验证说明。

## 工坊双语文案

同一条目分别维护以下两种语言，只有获准编辑工坊后才更新页面。发布前用实际双分支验证结果核对文案中的版本号。

- 简体中文标题 `Rebirth / 快速换种重开-不是农种我不玩`，简介见 [description.zh-CN.txt](description.zh-CN.txt)。
- 英文标题 `Rebirth — Quick Restart with a New Seed`，简介见 [description.en.txt](description.en.txt)。

在 Steam 条目的“编辑标题和描述”中先保存简体中文，再保存 English。分别使用 [中文](https://steamcommunity.com/sharedfiles/filedetails/?id=3840381989&l=schinese) 与 [英文](https://steamcommunity.com/sharedfiles/filedetails/?id=3840381989&l=english) 链接复核。上传文件不会自动发布这两份文案。

## 更新文件

在仓库根目录依次构建、核对内容，获授权后上传。

```powershell
.\build.ps1
.\tools\Prepare-WorkshopWorkspace.ps1
& 'I:\ModUploader-win-x64\ModUploader.exe' upload -w 'I:\ModUploader-win-x64\SeedRestartWorkshop' -i 3840381989
```

## 历史记录

v0.6.0 已于 2026-12-07 上传，发布 DLL SHA-256 为 `D1CE1C8E450816B2C19B65918D6DC1AD9D403D83BD926F567AAFED32F1ABCC68`。

0.2.1 public-beta 已上传成功，发布 DLL SHA-256 为 `A2910D2BCB54A2009C49F5C8AFC649A9D74AF5AF1163D23AAF46279AA03C0813`。v0.3.0 public-beta 已上传成功，发布 DLL SHA-256 为 `5383A6B5CBB6BDD7048D491301A91D3F10A84529E3991F08C3E3EEC84BA96624`。v0.4.0 public-beta 已上传成功，发布 DLL SHA-256 为 `3479BD14831FE47AA3F640E724979DB05433283788854C38B9A11EECC12ED687`。v0.4.1 public-beta 已上传成功，发布 DLL SHA-256 为 `44AA1DA3B6A04F9B957DFA42A083C5EA05BBF5EDE15049CCFA839CDA538DB8C1`。v0.5.0 已上传成功，发布 DLL SHA-256 为 `627CEF21062CB84F67D42C9FE5FEAB18BEC5B1DB2A791E9DEC3C1B2742A14A86`。v0.5.1 已上传成功，发布 DLL SHA-256 为 `5757059DF87F61753A4EF550BF30ECEC4FC157B2AC5D49894507BDFA1BBB4E0B`。v0.5.2 已上传成功，发布 DLL SHA-256 为 `37436077A116194979754FCEA4FF8B62D3CCC3C0E4F54963A731EB4B4E251669`。v0.5.3 已上传成功，发布 DLL SHA-256 为 `8FF9FC8891DFBEC9D91E5705671F95CB74F0585D32CD7F2C7994E2A08FCB0708`。

保留生成的 `mod_id.txt`，后续用同一工作区更新原条目，不要删除后再创建重复条目。
