---
name: vp-release-archive
description: 本 VP12 VisionPro 项目的提交、推送、版本号与审计基线归档流程。用户在本工作区说“提交推送”“提交并推送”或要求按惯例发版时使用。
---

# VP12 提交推送与版本归档

仅适用于当前工作区。只有用户明确要求提交/推送时才执行；不要主动提交。

## 1. 提交前验证

1. `git status --short` 和 `git diff --stat`，确认只包含本轮目标文件；不提交临时脚本、日志、图片。
2. 编译 Release x64：

```powershell
$vs = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$mb = & $vs -latest -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
& $mb 'WindowsFormsApplication1\WindowsFormsApplication1.csproj' /t:Build /p:Configuration=Release /p:Platform=x64 /v:minimal /nologo /clp:ErrorsOnly
```

必须确认 `$LASTEXITCODE -eq 0`。若 vswhere 找不到 MSBuild，再检查本机 VS 安装路径，不要臆造路径。

3. 运行测试并确认全绿：

```powershell
dotnet test 'WindowsFormsApplication1.Tests\WindowsFormsApplication1.Tests.csproj' -c Debug --nologo -v q
```

## 2. 提交代码

- 轮次取最近提交中的“第N轮”并递增；若一次提交包含多轮，写“第N/M轮”或按实际概括。
- 提交说明用中文，包含：问题现象、根因、修复要点、验证结果。
- 多行提交信息写入 `.git/COMMIT_MSG_TMP.txt`（UTF-8），用 `git commit -F`，完成后删除临时文件。
- 只 `git add` 明确列出的文件，不用 `git add -A`。
- 取得新提交短哈希：`git rev-parse --short=7 HEAD`。

## 3. 版本与日期戳

编辑 `WindowsFormsApplication1/BuildInfo.cs`：

- `Version = "yyyy.MM.dd+上一步短哈希"`，日期为当天；
- `BuildTime = "yyyy-MM-dd HH:mm:ss"`，使用当前本地时间。

编辑 `WindowsFormsApplication1/Form1.Designer.cs` 的 `label148.Text`：

- 格式为 `"YA" + MMdd`，例如 12 月 11 日为 `"YA1211"`。

## 4. 重建审计基线

在仓库根目录用 Windows PowerShell 5.1 执行随 skill 附带的脚本（避免 PS 7 与 5.1 的 UTF-8 差异）：

```powershell
$env:AUDIT_ROOT = (Get-Location).Path
powershell.exe -NoProfile -ExecutionPolicy Bypass -File '.cursor/skills/vp-release-archive/scripts/gen-audit-baseline.ps1'
```

检查：

- 输出 `COUNT=<n>`；
- `git diff -- audit-baseline.json` 应主要是 sha256 行变化；
- 若出现 path 行增删，必须核对是否为本轮有意新增/删除的源码文件。

## 5. 归档提交、编译、推送

1. 再次执行第 1 步的 Release x64 编译（BuildInfo 已变化）。
2. 提交 `BuildInfo.cs`、`Form1.Designer.cs`、`audit-baseline.json`：
   `版本号死值 <Version>，日期戳 <YAxxxx>，源码SHA-256基线随版本归档`
3. `git push origin master`。
4. `git status -sb` 确认与 origin/master 同步、工作区干净。
5. 最终回复两个提交哈希、版本号、测试数量、推送范围 `旧..新`。

禁止 force push；不要提交凭据、CrashDumps、Log、bin/obj 或用户未要求加入的文件。
