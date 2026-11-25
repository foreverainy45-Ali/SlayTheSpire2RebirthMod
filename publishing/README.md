# Rebirth / SeedRestart 发布工作区

状态：v0.5.4 已于 2026-11-25 构建并上传现有私密工坊条目；本轮加入 beta v0.114.0 与运行时能力检测，正式版单人和双人手动测试通过。封面和标题保持用户审核版本。

v0.5.4 发布 DLL SHA-256：`C5985636884FE280087F00F519AEFEDE00264F6699C24C313291B3C4F67815EC`。发布 DLL 不包含测试驱动，27 项协议/配置测试及四版接口/RNG 调用检查通过。

条目 ID：`3840381989`。  
工坊链接：https://steamcommunity.com/sharedfiles/filedetails/?id=3840381989

- `workshop.json`：工坊标题、说明和更新记录；保持 `private`。
- `image.png`：用户审核通过的 Rebirth 主题封面，512×512，636575 字节。
- `content/`：实际上传的 Mod 文件。只包含发布构建和使用/验证说明。
- 工坊前置：JmcModLib（条目 `3747526103`）；上传器已返回 `Added dependency`。
- `_template-backup/`：初始模板备份，不在上传内容目录内。

对应源码项目：`I:\slayTheSpireBranch`。

后续更新时，在上传工具目录执行：

```powershell
.\ModUploader.exe upload -w "I:\ModUploader-win-x64\SeedRestartWorkshop"
```

0.2.1 public-beta 已上传成功，发布 DLL SHA-256 为 `A2910D2BCB54A2009C49F5C8AFC649A9D74AF5AF1163D23AAF46279AA03C0813`。v0.3.0 public-beta 已上传成功，发布 DLL SHA-256 为 `5383A6B5CBB6BDD7048D491301A91D3F10A84529E3991F08C3E3EEC84BA96624`。v0.4.0 public-beta 已上传成功，发布 DLL SHA-256 为 `3479BD14831FE47AA3F640E724979DB05433283788854C38B9A11EECC12ED687`。v0.4.1 public-beta 已上传成功，发布 DLL SHA-256 为 `44AA1DA3B6A04F9B957DFA42A083C5EA05BBF5EDE15049CCFA839CDA538DB8C1`。v0.5.0 已上传成功，发布 DLL SHA-256 为 `627CEF21062CB84F67D42C9FE5FEAB18BEC5B1DB2A791E9DEC3C1B2742A14A86`。v0.5.1 已上传成功，发布 DLL SHA-256 为 `5757059DF87F61753A4EF550BF30ECEC4FC157B2AC5D49894507BDFA1BBB4E0B`。v0.5.2 已上传成功，发布 DLL SHA-256 为 `37436077A116194979754FCEA4FF8B62D3CCC3C0E4F54963A731EB4B4E251669`。v0.5.3 已上传成功，发布 DLL SHA-256 为 `8FF9FC8891DFBEC9D91E5705671F95CB74F0585D32CD7F2C7994E2A08FCB0708`；当前可见性保持 private。

保留生成的 `mod_id.txt`，后续用同一工作区更新原条目，不要删除后再创建重复条目。
