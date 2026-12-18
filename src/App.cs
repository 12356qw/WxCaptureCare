using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("WxCaptureCare")]
[assembly: AssemblyCompany("WxCaptureCare contributors")]
[assembly: AssemblyDescription("个人微信 4.2.1.56 的可逆配置重建与只读窗口检查")]
[assembly: AssemblyVersion("1.1.0.0")]
namespace WxCare
{
    internal sealed class ActionButton : Button
    {
        internal bool MainAction;
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            BackColor = Enabled ? (MainAction ? Color.FromArgb(0, 109, 93) : Color.FromArgb(229, 245, 240)) : Color.FromArgb(231, 236, 239);
            ForeColor = Enabled ? (MainAction ? Color.White : Color.FromArgb(0, 109, 93)) : Color.FromArgb(95, 105, 115);
            Invalidate();
        }
    }

    internal sealed class Dashboard : Form
    {
        static Color Ink = Color.FromArgb(25, 46, 57), Muted = Color.FromArgb(77, 99, 108), Green = Color.FromArgb(0, 109, 93), Amber = Color.FromArgb(161, 78, 9);
        static Color Pale = Color.FromArgb(229, 245, 240), Canvas = Color.FromArgb(244, 247, 249);
        readonly Label status, tip, storage, result, context, when;
        readonly ListBox windows = new ListBox();
        readonly Button reset, undo, start;
        readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer();
        bool busy = false;
        readonly Label installPath, configPath;
        readonly ToolTip detail = new ToolTip();
        string last = "";
        internal Dashboard()
        {
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Microsoft YaHei UI", 9F);
            Text = "WxCaptureCare   /   Windows x64";
            BackColor = Canvas;
            ForeColor = Ink;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            ClientSize = new Size(728, 688);
            var bar = Block(this, 0, 0, 728, 86, Ink);
            Txt(bar, "WxCaptureCare", 24, 10, 420, 37, 17, Color.White, true);
            Txt(bar, "个人微信   /   4.2.1.56   /   非官方工具", 26, 46, 465, 27, 9, Color.FromArgb(200, 221, 228), false);
            when = Txt(bar, "", 443, 25, 257, 35, 9, Color.FromArgb(182, 236, 222), false);
            when.TextAlign = ContentAlignment.MiddleRight;
            var card = Block(this, 18, 102, 692, 178, Color.White);
            status = Txt(card, "正在检查…", 16, 9, 496, 35, 13, Ink, true);
            Btn(card, "立即复查", 554, 12, 120, 31, false, delegate
            {
                RefreshState();
            });
            tip = Txt(card, "", 17, 47, 660, 26, 9, Muted, false);
            windows.SetBounds(18, 80, 656, 82);
            windows.IntegralHeight = false;
            windows.BackColor = Canvas;
            windows.BorderStyle = BorderStyle.None;
            windows.ForeColor = Ink;
            windows.Font = new Font("Microsoft YaHei UI", 9.75F);
            windows.DrawMode = DrawMode.OwnerDrawFixed;
            windows.ItemHeight = 27;
            windows.DrawItem += delegate (object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0 || e.Index >= windows.Items.Count)
                    return;
                var rect = new Rectangle(e.Bounds.Left + 8, e.Bounds.Top, e.Bounds.Width - 15, e.Bounds.Height);
                string s = windows.Items[e.Index].ToString();
                TextRenderer.DrawText(e.Graphics, s, windows.Font, rect, s.Contains("0x11") ? Amber : Ink, Canvas, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            card.Controls.Add(windows);
            var select = Block(this, 18, 294, 692, 85, Color.White);
            Btn(select, "选择主程序", 14, 8, 130, 31, false, PickExe);
            Btn(select, "选择数据目录", 14, 46, 130, 31, false, PickFolder);
            installPath = Txt(select, "", 158, 6, 516, 32, 9, Muted, false);
            configPath = Txt(select, "", 158, 44, 516, 32, 9, Muted, false);
            installPath.AutoEllipsis = configPath.AutoEllipsis = true;
            var next = Block(this, 18, 393, 692, 208, Color.White);
            Txt(next, "公共配置重建", 16, 8, 161, 35, 12, Ink, true);
            var badge = Txt(next, "实验功能", 158, 14, 78, 25, 9, Green, true);
            badge.BackColor = Pale;
            badge.TextAlign = ContentAlignment.MiddleCenter;
            storage = Txt(next, "", 244, 10, 428, 33, 9, Muted, false);
            storage.TextAlign = ContentAlignment.MiddleRight;
            context = Txt(next, "", 17, 49, 661, 49, 9.5F, Ink, false);
            reset = Btn(next, "1   备份并重建", 18, 107, 207, 42, true, delegate
            {
                Act("reset");
            });
            start = Btn(next, "2   启动 4.2.1.56", 239, 107, 213, 42, false, delegate
            {
                Act("start");
            });
            undo = Btn(next, "恢复原配置", 466, 107, 207, 42, false, delegate
            {
                Act("undo");
            });
            result = Txt(next, "目录请选微信「设置 → 账号与存储」对应的 xwechat_files。退出微信后方可操作。", 17, 155, 660, 48, 9, Muted, false);
            Txt(this, "修复后请登录并打开聊天主窗口，用 PrtSc 实测。", 22, 610, 537, 29, 9.5F, Ink, true);
            Txt(this, "不截图，不读取聊天，不修改微信程序。关闭本工具即停止检测。", 22, 641, 545, 32, 9, Muted, false);
            Btn(this, "使用说明", 578, 621, 129, 40, false, HelpNow);
            clock.Interval = 1900;
            clock.Tick += delegate
            {
                if (!busy)
                    RefreshState();
            };
            Shown += delegate
            {
                Client.FindBuild();
                RefreshState();
                clock.Start();
            };
            FormClosed += delegate
            {
                clock.Dispose();
                detail.Dispose();
            };
        }

        static Panel Block(Control p, int x, int y, int w, int h, Color bg)
        {
            var a = new Panel
            {
                BackColor = bg
            };
            a.SetBounds(x, y, w, h);
            p.Controls.Add(a);
            return a;
        }

        static Label Txt(Control p, string s, int x, int y, int w, int h, float size, Color c, bool bold)
        {
            var l = new Label
            {
                Text = s,
                AutoSize = false,
                BackColor = Color.Transparent,
                Font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = c,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            l.SetBounds(x, y, w, h);
            p.Controls.Add(l);
            return l;
        }

        static Button Btn(Control p, string s, int x, int y, int w, int h, bool primary, Action action)
        {
            var b = new ActionButton
            {
                MainAction = primary,
                Text = s,
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                BackColor = primary ? Green : Pale,
                ForeColor = primary ? Color.White : Green,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.SetBounds(x, y, w, h);
            p.Controls.Add(b);
            b.Click += delegate
            {
                action();
            };
            return b;
        }

        void Message(string text, bool error)
        {
            result.Text = text;
            result.ForeColor = error ? Amber : Green;
        }

        void PickExe()
        {
            using (var d = new OpenFileDialog())
            {
                d.Title = "选择已安装的微信主程序";
                d.FileName = "Weixin.exe";
                d.Filter = "Weixin.exe|Weixin.exe";
                d.RestoreDirectory = true;
                if (d.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    Client.SelectExe(d.FileName);
                    Message("已核对主程序与核心组件。", false);
                }
                catch (Exception e)
                {
                    Client.Exe = "";
                    Message(e.Message, true);
                }

                RefreshState();
            }
        }

        void PickFolder()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "选择存储位置中的 xwechat_files 文件夹。请勿选择他人的文件夹。";
                d.ShowNewFolderButton = false;
                if (d.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    Client.SelectRoot(d.SelectedPath);
                    Message("已选定数据目录。退出个人微信后方可操作。", false);
                }
                catch (Exception e)
                {
                    Client.Store = null;
                    Message(e.Message, true);
                }

                RefreshState();
            }
        }

        void HelpNow()
        {
            MessageBox.Show(this, "先在微信「设置 → 通用」核对两个选项。\r\n• 关闭「演示屏幕时隐藏微信主窗口」。\r\n• 开启「点击截图按钮时保留当前窗口」。\r\n\r\n如果仍然异常，可尝试实验性重建。\r\n1. 核对主程序，选择本人微信使用的 xwechat_files。退出托盘个人微信，点「备份并重建」。\r\n2. 点击「启动 4.2.1.56」并自行登录。可能要扫码，多个账号的设置可能重置。若看不到原记录或保存位置变化，请先退出并恢复原配置。\r\n3. 关闭设置和其他微信窗口，保留聊天主窗口，按 PrtSc。标记 0x11 代表排除，0x00 仍需手动确认。工具不会检查截图内容。\r\n4. 无效或想撤销时，先退出个人微信，点「恢复原配置」。恢复只涵盖原来的两份文件。\r\n\r\n备份位于所选目录下的 all_users\\.WxCaptureCare-1，请勿外传。", "使用说明", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        internal void RefreshState()
        {
            when.Text = DateTime.Now.ToString("HH:mm:ss") + "   ·   只读检测";
            bool running = true;
            reset.Enabled = start.Enabled = undo.Enabled = false;
            try
            {
                List<Client.Row> rows = Client.Inspect(out running);
                status.Text = Client.State(rows, running);
                status.ForeColor = rows.Any(r => r.Flag != 0) ? Amber : Ink;
                string[] lines = rows.Select(r => r.Label).ToArray();
                if (lines.Length == 0)
                    lines = new[]
                    {
                        running ? "  暂无可见的微信窗口，可能已最小化或在其他桌面。" : "  未检测到个人微信进程。"
                    };
                string key = String.Join("|", lines);
                if (key != last)
                {
                    windows.BeginUpdate();
                    windows.Items.Clear();
                    windows.Items.AddRange(lines);
                    windows.EndUpdate();
                    last = key;
                }

                tip.Text = rows.Any(r => !r.InTarget) ? "运行中的微信与已校验路径不符或尚未校验。请核对版本及路径。" : rows.Count > 1 ? "有多个窗口。请关闭设置、提示框和独立窗口，仅保留聊天主窗口。" : "只检查可见窗口。登录框或设置页的 0x00 不能证明聊天窗口可截屏。";
                bool validated = !String.IsNullOrEmpty(Client.Exe);
                installPath.Text = validated ? Client.Exe : "未检测到已验证的 4.2.1.56，可手动选择 Weixin.exe";
                configPath.Text = Client.Store == null ? "选择当前微信的 xwechat_files 文件夹，仅在本次打开时有效" : Client.Settings;
                detail.SetToolTip(installPath, installPath.Text);
                detail.SetToolTip(configPath, configPath.Text);
                if (Client.Store == null)
                {
                    storage.Text = "尚未选择数据目录";
                    context.Text = "默认只读检测。重建会移开两份公共配置，可能需要重新扫码并重置多个账号的偏好。只有在设置已核对、截图仍失败时才考虑使用。";
                    return;
                }

                bool active = Client.Store.HasCurrent();
                bool pair = Client.Store.PairPresent();
                bool canPrepare = true;
                try
                {
                    Client.CheckLocation();
                }
                catch
                {
                    canPrepare = false;
                }

                storage.Text = (active ? "已有备份  ·  可回退" : "尚未重建") + "   /   " + (pair ? "两份文件均在" : "配置尚未齐全");
                context.Text = active ? "已有一份备份。若截图已恢复，请保留现状。恢复原配置可能导致问题复现。" : !canPrepare ? "本机微信数据路径不符，重建已停用。还原仅使用备份所在的原始目录。" : "只移开 global_config 和 global_config.crc，由微信下次启动时重建。可能需重新扫码，并重置多个账号共用的偏好。不能保证恢复截图。";
                if (running)
                    context.Text = "请先结束传输并从托盘退出个人微信，关闭窗口可能仍在后台。\r\n" + (active ? "原配置已备份。如截图正常，无需再操作。撤销需退出后点「恢复原配置」。" : "重建可能需重新扫码并重置多个账号共用的偏好，不能保证恢复截图。");
                if (!running && !validated)
                    context.Text = "未通过 4.2.1.56 校验，请选择支持的主程序。已有备份仍可恢复。";
                reset.Enabled = !running && !active && pair && canPrepare && validated;
                undo.Enabled = !running && active && canPrepare;
                start.Enabled = !running && validated && canPrepare && File.Exists(Client.Exe);
            }
            catch (Exception e)
            {
                storage.Text = "检查未完成";
                context.Text = e.Message;
                status.Text = "无法确认当前状态";
                status.ForeColor = Amber;
                windows.Items.Clear();
                last = "";
            }
        }

        bool Confirm(string body)
        {
            return MessageBox.Show(this, body, "请确认操作范围", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        void Act(string action)
        {
            busy = true;
            try
            {
                Client.RequireClosed();
                if (action == "reset" && !Confirm("实验性操作，无法保证解决 Windows 微信的截屏问题。\r\n\r\n请核对下方路径。将先校验并备份个人微信的两份公共配置，再从原位置移开它们。不会操作聊天数据库、企业微信或客户端程序。\r\n\r\n这可能重置多账号的偏好、自动登录状态及存储选项。请确认手机可用于登录，重要数据已妥善保存。备份请勿外传。\r\n\r\n主程序  " + Client.Exe + "\r\n原目录  " + Client.Settings + "\r\n文件  global_config、global_config.crc\r\n\r\n是否继续？"))
                    return;
                if (action == "undo" && !Confirm("将还原重建前的两份原配置，另存重建后的文件。重建后更改的偏好可能失效。仅在原数据盘上恢复。\r\n原目录  " + Client.Settings + "\r\n\r\n是否继续？"))
                    return;
                Client.CheckLocation();
                UseWaitCursor = true;
                if (action == "reset")
                {
                    Client.Validate();
                    Client.CheckLocation();
                    Client.Store.Reset();
                    Message("备份已校验，原配置已移开。请点击「启动 4.2.1.56」，登录后手动复测。", false);
                }
                else if (action == "undo")
                {
                    Client.Store.Restore();
                    Message("原来的两份文件均已还原并校验。请重新启动微信，确认设置与登录状态。", false);
                }
                else
                {
                    Client.Launch();
                    Message("已请求启动已校验的微信。登录后检查运行版本和聊天主窗口，再手动测试。", false);
                }
            }
            catch (Exception e)
            {
                Message("没有完成操作。请按提示处理后重试。", true);
                MessageBox.Show(this, e.Message, "操作未完成", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                UseWaitCursor = false;
                busy = false;
                RefreshState();
            }
        }
    }

    internal static class App
    {
        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                if (args.Length > 0)
                {
                    if (args.Length != 1 || args[0] != "--check")
                        return 2;
                    bool running;
                    var rows = Client.Inspect(out running);
                    Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
                    Console.WriteLine(Client.State(rows, running));
                    foreach (var r in rows)
                        Console.WriteLine(r.Label);
                    Client.FindBuild();
                    Console.WriteLine("verifiedBuild=" + (Client.Exe.Length > 0) + "; processes=" + running);
                    return 0;
                }

                bool first;
                using (var mutex = new Mutex(true, @"Local\WxCaptureCare_42156_2026", out first))
                {
                    if (!first)
                    {
                        MessageBox.Show("助手已在运行，请切回已打开的窗口。");
                        return 1;
                    }

                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new Dashboard());
                }

                return 0;
            }
            catch (Exception e)
            {
                if (args.Length == 0)
                    MessageBox.Show(e.Message, "启动未完成");
                else
                    Console.WriteLine(e.Message);
                return 1;
            }
        }
    }
}
