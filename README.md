# WxCaptureCare

## 用途

**微信窗口明明在屏幕上，截图里却只有它背后的桌面？** WxCaptureCare 用于排查 Windows 个人微信的这类截图异常。若你已关闭「设置 → 通用 → 演示屏幕时隐藏微信主窗口」，按 `PrtSc` 或 `Win + Shift + S` 仍截不到微信，可以按以下顺序排查。

- **先做只读检查。** 工具显示 Windows 记录的窗口捕获标记，帮助判断微信窗口是否被排除在截图之外。它不会截取屏幕、修改窗口标记或改写微信程序。单凭标记无法确定异常原因。
- **必要时尝试重建配置。** 只有在你完全退出个人微信并确认操作后，工具才会备份并移开两份公共配置，让微信在下次启动时重新生成。可通过「恢复原配置」还原这两份文件。

**截图正常时无需重建。** 重建不保证恢复截图，可能需要重新扫码，并影响同一数据目录下多个账号的登录状态和偏好。

仅在你有权管理的电脑和数据目录上使用。请尊重他人隐私，勿用于绕过单位的截屏限制或他人设置的隐私保护。

本工具为非官方项目，与腾讯无隶属关系。工具不读取聊天数据库、不代为登录、不联网传输数据。配置备份可能含有隐私信息，请勿上传。

## 下载

[下载 Windows x64 预发布版](https://github.com/12356qw/WxCaptureCare/releases/download/v1.1.0-rc.1/WxCaptureCare-1.1.0-rc.1-win-x64.zip) · [版本说明和 SHA-256 校验文件](https://github.com/12356qw/WxCaptureCare/releases/tag/v1.1.0-rc.1) · [MIT 许可证](https://github.com/12356qw/WxCaptureCare/blob/main/LICENSE)

下载后先核对压缩包的 SHA-256，再解压并运行 WxCaptureCare.exe。此候选版未进行数字签名。

## 兼容范围

- Windows x64，.NET Framework 4.8，个人微信 4.2.1.56。程序内置了一个已验证构建的主程序和核心组件 SHA-256。即使版本号相同，文件内容不同也会停用重建与启动。
- 支持本机固定磁盘，数据目录必须位于 NTFS。暂不支持网络盘、符号链接、联接目录或企业微信。请用本人的普通 Windows 账户运行。受 .NET Framework 路径长度限制，若备份归档路径可能过长，工具会在移动文件前停止。
- 原型在一台 Windows 11 电脑上重建后，用户重新扫码，聊天主窗口从 `0x11` 变为 `0x00`，实际截图恢复。配置与登录状态同时发生变化，无法确定单一参数，也无法保证其他设备有效。
- 公开候选版加入了手动选目录和版本识别，完成了模拟文件测试与只读实机检查。未在多台电脑上验证真实重建。

## 先检查

1. 在个人微信「设置 → 通用」核对「演示屏幕时隐藏微信主窗口」与「点击截图按钮时保留当前窗口」。如果是本人希望保留的隐私设置，请勿重建。
2. 运行 `WxCaptureCare.exe`。关闭微信设置、登录框和独立聊天窗口，保持一个聊天主窗口可见，检查窗口大小、版本和标记。
3. 正常使用 PrtSc 实测。若截图成功，关闭工具即可。

| 标记 | 含义 |
| --- | --- |
| `0x00` | 当前窗口没有通过此标记限制捕获。仍需实际测试。 |
| `0x01` | 窗口内容仅在显示器上可见。 |
| `0x11` | 系统在适用的捕获方式下排除此窗口。 |
| 未读到 | 检测失败。不能据此判定截图正常或异常。 |

## 尝试重建

1. 先确认手机可以登录，妥善备份重要数据。在微信的「账号与存储」中确认本人的实际存储位置。
2. 工具优先查找注册的微信安装目录，也可以手动选择已安装的 `Weixin.exe`。在「选择数据目录」中直接选择 `xwechat_files`。如果看不到这两份公共配置，请勿新建空文件。
3. 结束通话和传输，保存草稿，右键系统托盘中的个人微信图标，选择「退出」。工具不会强行结束进程。
4. 点击「备份并重建」，核对弹窗中的路径后再确认。工具将检查两份原件的 SHA-256 备份，再移开原文件。遇到占用、残留备份或异常状态时会停止。
5. 点「启动 4.2.1.56」，自行登录。只确认本人刚发起的登录。如果发现原聊天记录不可见、存储位置改变或登录异常，停止迁移和清理，先按下方步骤还原。
6. 确认聊天主窗口、存储位置和隐私偏好，重新实测截图。如果正常，请保留当前状态。无需让工具常驻。

## 回退和数据保护

在原数据盘上选择同一个 `xwechat_files`，完全退出个人微信后点击「恢复原配置」。此操作独立于当前微信版本。还原前会校验原备份，另存内容不同的新文件，恢复原来的两份文件。恢复旧文件也可能让旧问题重现。工具无法保证恢复登录会话、NTFS 元数据或其他偏好。

| 相对 xwechat_files 的路径 | 用途 |
| --- | --- |
| `all_users/config/global_config`、`all_users/config/global_config.crc` | 仅处理这两份文件 |
| `all_users/.WxCaptureCare-1/Current/Original` | 原配置的校验副本 |
| `all_users/.WxCaptureCare-1/Current/Parked` | 移开的原文件 |
| `all_users/.WxCaptureCare-1/Restored-*` | 已完成恢复的本地归档，含恢复前另存的文件 |

没有自动清理或上传备份的功能。两次文件移动并非原子事务。中途断电、意外退出或出现中断提示时，请先保持微信退出，优先尝试「恢复原配置」。若校验失败，请保留原件，不要尝试覆盖备份或重复重建。换电脑或更换 Windows 用户后不能保证备份可用。

## 从源码构建

在 Windows 本地 NTFS 目录解压源码，打开终端运行以下命令。不需要额外的 NuGet 依赖。

```powershell
.\Build.cmd
.\Test.cmd
```

可执行文件位于 `bin\WxCaptureCare.exe`。测试仅在 `bin\.test-run-*` 下使用合成数据。请确保构建后的 bin 目录完整路径（含末尾分隔符）不超过 90 个字符，留出测试子目录和归档文件所需的路径长度。程序的 `--check` 参数只读检查并写入标准输出，退出码 0 表示检查完成。图形程序在部分终端需要重定向才能查看输出。

## 反馈与参考

反馈请只提供 Windows 和微信版本、标记读数、操作步骤和经过脱敏的错误信息。不要提供配置、账号、原始日志、登录二维码或聊天截图。

- [Windows GetWindowDisplayAffinity](https://learn.microsoft.com/zh-cn/windows/win32/api/winuser/nf-winuser-getwindowdisplayaffinity)
- [Windows 窗口显示标记说明](https://learn.microsoft.com/zh-cn/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity)
- [Aanlik 的 macOS 案例](https://github.com/Aanlik/wechat-screenshot-restore) 与 [DarkKandaoMaster 的 macOS 配置重建思路](https://github.com/DarkKandaoMaster/wechat-mac-screenshot-fix)。Windows 代码独立实现，未包含这两个项目的代码或安装包。
- [腾讯客服微信专区](https://kf.qq.com/product/weixin.html)



# WxCaptureCare

[简体中文](https://github.com/12356qw/WxCaptureCare/blob/main/README.md) · **English** · [MIT license](https://github.com/12356qw/WxCaptureCare/blob/main/LICENSE)

**Does WeChat disappear from screenshots even though you can see it on your screen?** WxCaptureCare helps you diagnose this issue in the personal edition of WeChat for Windows. It reads the capture setting that Windows reports for each visible WeChat window.

Start with the read-only check. If screenshots already work, you can close the tool. If the problem persists after you check your WeChat settings, you can try rebuilding two shared configuration files.

> [!WARNING]
> Rebuilding is experimental. It may require you to scan a QR code to sign in again and may reset preferences or sign-in state for multiple accounts that share the same data folder. It may not restore screenshots. Back up important data first.

WxCaptureCare is an independent project with no affiliation with Tencent. It does not take screenshots, change window capture flags, modify WeChat binaries, read chat databases, sign you in, or send data over the network. Use it only on computers and data folders you are authorized to manage. Respect other people's privacy and your organization's screen capture policies.

## Download

[Download v1.1.0-rc.1 for Windows x64](https://github.com/12356qw/WxCaptureCare/releases/download/v1.1.0-rc.1/WxCaptureCare-1.1.0-rc.1-win-x64.zip) · [SHA-256 checksums](https://github.com/12356qw/WxCaptureCare/releases/download/v1.1.0-rc.1/SHA256SUMS.txt) · [Release notes](https://github.com/12356qw/WxCaptureCare/releases/tag/v1.1.0-rc.1)

This release candidate is **unsigned**. Before extracting the ZIP, open PowerShell in the download folder and run the following command. Compare the result with the entry for the Windows ZIP in `SHA256SUMS.txt`.

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath .\WxCaptureCare-1.1.0-rc.1-win-x64.zip
```

If the hashes match, extract the ZIP and run `WxCaptureCare.exe` under your usual Windows account. **The interface is in Chinese.** This guide includes the Chinese button labels alongside their English meanings.

## Compatibility

- Windows x64 with .NET Framework 4.8. The tool supports personal WeChat (Weixin). WeCom is unsupported.
- Rebuilding and launching WeChat require a verified build of **4.2.1.56**. The tool checks the version and the SHA-256 hashes of both `Weixin.exe` and `Weixin.dll`. A different build with the same version number will fail these checks. You can still restore an existing backup.
- Use a local fixed drive and an NTFS data folder. Network drives, symbolic links, and directory junctions are unsupported. If the backup or recovery paths could exceed the supported length, the tool stops before moving files.

## Check the window first

1. In WeChat, open **设置 → 通用** (Settings → General). Check **演示屏幕时隐藏微信主窗口** (Hide the main window during screen sharing). If you want this protection, leave it on and stop here. To include WeChat in screenshots, turn it off. If you use WeChat's own screenshot button, also turn on **点击截图按钮时保留当前窗口** (Keep the current window visible when taking a screenshot).
2. Close the settings window, sign-in dialogs, and separate chat windows. Leave the main chat window visible.
3. Open WxCaptureCare and click **立即复查** (Check again). Use the window dimensions and WeChat version to identify the main window. You can run this check without selecting a data folder.
4. Take a screenshot yourself with `PrtSc` or `Win + Shift + S`. If the window appears in the screenshot, no further action is needed.

| Reading | What it means |
| --- | --- |
| `0x00` | This flag places no restriction on capture. Verify with an actual screenshot. |
| `0x01` | Window content is visible only on the physical display. |
| `0x11` | Windows excludes the window from capture methods that honor this setting. |
| 未读到 (unavailable) | The tool could not read the flag. The result is inconclusive. |

Check the reading for the **main chat window**. The settings window or sign-in dialog may have a different value. The flag alone cannot tell you why a window is missing from a screenshot.

## Rebuild the configuration (optional)

Only consider this step if the window is still missing after the checks above.

1. Make sure you can sign in on your phone. Back up important data and check the current storage location in WeChat under **账号与存储** (Account and Storage).
2. WxCaptureCare looks for WeChat in its registered installation folder and the default installation folder. If necessary, click **选择主程序** (Select executable) and choose your installed `Weixin.exe`.
3. Click **选择数据目录** (Select data folder) and choose the `xwechat_files` folder itself. If either shared file listed below is missing, do not create empty replacements.
4. Finish calls and file transfers, save drafts, then right-click the personal WeChat icon in the system tray and choose **退出** (Quit). Closing the main window may leave WeChat running. WxCaptureCare will not force it to quit.
5. Click **备份并重建** (Back up and rebuild). Check the paths in the confirmation dialog before you proceed. The tool verifies both backup copies using SHA-256 before moving the originals aside. Locked files, a pending backup, or a failed safety check can prevent the operation.
6. Once the backup step succeeds, click **启动 4.2.1.56** (Launch 4.2.1.56). WeChat recreates the files on startup. Sign in yourself and approve only a sign-in request you initiated.
7. Check your chat history, storage location, and privacy preferences. Test another screenshot. If everything works, close WxCaptureCare. It does not need to run in the background.

**If chats are missing, the storage location has changed, or sign-in behaves unexpectedly, stop before migrating or deleting anything.** Follow the recovery steps below.

## Restore the original files

Quit WeChat completely. In WxCaptureCare, select the same `xwechat_files` folder on the original drive and click **恢复原配置** (Restore original configuration). Review the prompt and confirm.

The tool verifies the backup, saves any replacement files that differ from the originals, then restores the original pair. This can bring back the screenshot problem. Restoring these files cannot guarantee recovery of a sign-in session, NTFS metadata, or other preferences.

| Path relative to `xwechat_files` | Contents |
| --- | --- |
| `all_users/config/global_config` and `all_users/config/global_config.crc` | The two shared configuration files the tool handles |
| `all_users/.WxCaptureCare-1/Current/Original` | Verified copies of the originals |
| `all_users/.WxCaptureCare-1/Current/Parked` | Original files moved aside during the rebuild |
| `all_users/.WxCaptureCare-1/Restored-*` | Local recovery archive, including any changed files saved before restoration |

The two files move separately. **If power fails or the operation is interrupted, keep WeChat closed and try 恢复原配置 before launching it again.** If verification fails, preserve the original files and backups. Do not overwrite them or repeat the rebuild.

Backups may contain private information. Keep them local and never upload them. The tool does not upload or automatically delete backups. Recovery may fail on another computer or under a different Windows account.

## What has been tested

In a prototype test on one Windows 11 PC, screenshots worked again after the user rebuilt the configuration and signed back in. The main window's flag changed from `0x11` to `0x00`. Both the configuration and the sign-in state changed, so the test did not isolate a single cause.

The public release candidate adds manual folder selection and build verification. It passed 23 tests with synthetic files and underwent a read-only check on a real PC. The rebuild procedure has not been validated across multiple PCs.

## Build and test from source

Extract the [source archive](https://github.com/12356qw/WxCaptureCare/releases/download/v1.1.0-rc.1/WxCaptureCare-1.1.0-rc.1-source.zip) to a local NTFS folder on Windows. From the project root, run the following commands in PowerShell. No additional NuGet packages are required.

```powershell
.\Build.cmd
.\Test.cmd
```

The executable is written to `bin\WxCaptureCare.exe`. The tests use synthetic data under `bin\.test-run-*`. Keep the full path to `bin\`, including the trailing backslash, at or below 90 characters so the tests have room for nested directories and recovery archives.

For a read-only check from PowerShell, run the following command from the project root. Piping the output makes it visible in terminals that do not display standard output from GUI applications.

```powershell
.\bin\WxCaptureCare.exe --check | Out-Host
```

Exit code `0` means the check completed. `verifiedBuild=True` means the tool found a matching installation. The running copy of WeChat may be different. Test a screenshot yourself to confirm that capture works.

## Report a problem

Include only your Windows and WeChat versions, the flag reading, the steps you took, and any error message with identifying details removed. Redact local paths and usernames. Never share configuration files, backups, account details, raw logs, sign-in QR codes, or chat screenshots.

## References

- Microsoft Learn — [GetWindowDisplayAffinity](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getwindowdisplayaffinity) and [window display affinity values](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity)
- Related macOS projects — [Aanlik's screenshot restoration project](https://github.com/Aanlik/wechat-screenshot-restore) and [DarkKandaoMaster's configuration rebuild approach](https://github.com/DarkKandaoMaster/wechat-mac-screenshot-fix). The Windows implementation was written independently and includes no code or installers from either project.
- [Tencent WeChat Support](https://kf.qq.com/product/weixin.html) (Chinese)
