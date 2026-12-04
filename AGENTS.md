# AGENTS.md

## 代码修改后的构建与重启

本项目是 .NET 10 + Avalonia 桌面应用，运行时为 Windows。每次修改源码后，必须自动完成「结束进程 → 构建 → 重启」，让用户直接看到最新界面：

```powershell
Get-Process SourceGit -ErrorAction SilentlyContinue | Stop-Process -Force
dotnet build src\SourceGit.csproj -c Release --nologo
Start-Process -FilePath 'src\bin\Release\net10.0\SourceGit.exe' -WorkingDirectory '<仓库根目录>'
```

注意事项：

- 构建前必须先结束正在运行的 `SourceGit` 进程，否则 `bin\Release\net10.0\SourceGit.exe` 会被占用，导致 MSB3027/MSB3021 构建失败。
- 构建失败时不要直接重启旧程序，先修复编译错误。
- 只构建，不需要 `dotnet publish`/AOT；日常验证用 `Release` 配置即可。
- 启动后确认新进程存在，必要时向用户说明新 PID。
