using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Security.Principal;
using System.Security.AccessControl;
using System.Security.Cryptography;

namespace WxCare
{
    internal sealed class PairStore
    {
        internal readonly string Config, Home, Current;
        internal static readonly string[] Names =
        {
            "global_config",
            "global_config.crc"
        };
        readonly Action guard;
        internal PairStore(string dir, Action ensureClosed)
        {
            Config = Path.GetFullPath(dir);
            Home = Path.Combine(Directory.GetParent(Config).FullName, ".WxCaptureCare-1");
            Current = Path.Combine(Home, "Current");
            guard = ensureClosed;
        }

        internal static void Check(bool ok, string why)
        {
            if (!ok)
                throw new InvalidOperationException(why);
        }

        internal static void CleanDir(string d)
        {
            DirectoryInfo dir = new DirectoryInfo(d);
            while (dir != null)
            {
                Check(dir.Exists && (dir.Attributes & FileAttributes.ReparsePoint) == 0, "目录不存在、无法访问或为链接，已停止。请检查原始目录。");
                dir = dir.Parent;
            }
        }

        internal static bool FileHere(string path)
        {
            try
            {
                var a = File.GetAttributes(path);
                Check((a & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0, "遇到非普通文件，操作已停止。");
                return true;
            }
            catch (FileNotFoundException)
            {
                return false;
            }
        }

        internal static string Digest(string path, bool exclusive)
        {
            Check(FileHere(path), "缺少文件 " + Path.GetFileName(path));
            using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, exclusive ? FileShare.None : FileShare.Read))
            using (var sha = SHA256.Create())
            {
                if (exclusive)
                    Check(s.Length <= 16 * 1024 * 1024, "配置大小异常，已停止。");
                return BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "");
            }
        }

        internal static string Token()
        {
            return DateTime.Now.ToString("yyyyMMdd-HHmmss-") + Guid.NewGuid().ToString("N").Substring(0, 10);
        }

        static void PrivateDir(string d)
        {
            CleanDir(Directory.GetParent(d).FullName);
            var me = WindowsIdentity.GetCurrent().User;
            var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            if (!Directory.Exists(d))
            {
                var acl = new DirectorySecurity();
                acl.SetAccessRuleProtection(true, false);
                foreach (SecurityIdentifier sid in new[]
                {
                    me,
                    system
                }

                )
                {
                    acl.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                }

                Directory.CreateDirectory(d, acl);
            }

            CleanDir(d);
            var perms = Directory.GetAccessControl(d);
            Check(perms.AreAccessRulesProtected, "备份目录权限异常，不能继续。");
            foreach (FileSystemAccessRule rule in perms.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            {
                if (rule.AccessControlType == AccessControlType.Allow)
                    Check(rule.IdentityReference.Equals(me) || rule.IdentityReference.Equals(system), "备份目录权限不符合要求。");
            }
        }

        static void Duplicate(string source, string dest, string digest)
        {
            Check(Digest(source, true) == digest, "源文件已变化，请重新检查。");
            using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.None))
            using (var output = new FileStream(dest, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                input.CopyTo(output);
                output.Flush(true);
            }

            Check(Digest(dest, true) == digest, "备份校验失败。");
        }

        internal bool HasCurrent()
        {
            CleanDir(Config);
            if (!Directory.Exists(Home))
                return false;
            CleanDir(Home);
            if (!Directory.Exists(Current))
                return false;
            CleanDir(Current);
            return true;
        }

        internal bool PairPresent()
        {
            CleanDir(Config);
            return Names.All(n => FileHere(Path.Combine(Config, n)));
        }

        // No replacement or deletion. Every operation is a move to an unoccupied name.
        sealed class Op
        {
            internal string From, To, Hash;
            internal Op(string a, string b, string h)
            {
                From = a;
                To = b;
                Hash = h;
            }
        }

        void Transact(List<Op> ops, Action close, Action undoComplete)
        {
            var done = new Stack<Op>();
            try
            {
                foreach (var op in ops)
                {
                    guard();
                    Check(Digest(op.From, true) == op.Hash, "文件已改变，已停止。");
                    File.Move(op.From, op.To);
                    done.Push(op);
                    Check(Digest(op.To, true) == op.Hash, "移动后校验失败。");
                }

                guard();
                close();
            }
            catch (Exception e)
            {
                try
                {
                    while (done.Count > 0)
                    {
                        var op = done.Peek();
                        guard();
                        Check(Digest(op.To, true) == op.Hash, "当前文件已经变化。");
                        File.Move(op.To, op.From);
                        done.Pop();
                    }

                    undoComplete();
                }
                catch (Exception)
                {
                    throw new IOException("操作中断。原件备份仍在 Current。请完全退出微信，先点「恢复原配置」，恢复前切勿启动微信。原因：" + e.Message);
                }

                throw new IOException("操作已停止，已回到本次操作前的状态。" + e.Message);
            }
        }

        // Reserve room for Restored-<token>/After-<token>/global_config.crc.
        internal static void CheckLength(string home)
        {
            string sample = new string('0', 26);
            string longest = Path.Combine(home, "Restored-" + sample, "After-" + sample, Names[1]);
            Check(longest.Length < 255, "数据路径过长，无法安全保留恢复归档。未移动文件。");
        }

        internal void Reset()
        {
            guard();
            CleanDir(Config);
            Check(!HasCurrent(), "已有备份或上次操作中断。请先恢复原配置。");
            Check(PairPresent(), "没有同时找到两份公共配置，未操作。");
            var hashes = Names.Select(n => Digest(Path.Combine(Config, n), true)).ToArray();
            Check(Names.All(n => new FileInfo(Path.Combine(Config, n)).Length > 0), "发现空配置文件，已停止。");
            CheckLength(Home);
            PrivateDir(Home);
            string staging = Path.Combine(Home, "Preparing-" + Token());
            Directory.CreateDirectory(staging);
            string orig = Path.Combine(staging, "Original");
            Directory.CreateDirectory(orig);
            Directory.CreateDirectory(Path.Combine(staging, "Parked"));
            for (int i = 0; i < 2; i++)
                Duplicate(Path.Combine(Config, Names[i]), Path.Combine(orig, Names[i]), hashes[i]);
            using (var f = new FileStream(Path.Combine(staging, "sha256.txt"), FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var data = Encoding.ASCII.GetBytes(string.Join("\r\n", hashes));
                f.Write(data, 0, data.Length);
                f.Flush(true);
            }

            guard();
            Directory.Move(staging, Current);
            var plan = new List<Op>();
            for (int i = 0; i < 2; i++)
                plan.Add(new Op(Path.Combine(Config, Names[i]), Path.Combine(Current, "Parked", Names[i]), hashes[i]));
            Transact(plan, delegate
            {
                Check(Names.All(n => !FileHere(Path.Combine(Config, n))), "配置被其他程序重新创建。");
            }, delegate
            {
                Directory.Move(Current, Path.Combine(Home, "Cancelled-" + Token()));
            });
        }

        internal string Restore()
        {
            guard();
            Check(HasCurrent(), "没有待恢复的备份。");
            CheckLength(Home);
            PrivateDir(Home);
            var orig = Path.Combine(Current, "Original");
            CleanDir(orig);
            string proof = Path.Combine(Current, "sha256.txt");
            Check(FileHere(proof) && new FileInfo(proof).Length < 512, "备份记录异常。");
            var hashes = File.ReadAllLines(proof, Encoding.ASCII);
            Check(hashes.Length == 2, "备份记录损坏。");
            for (int i = 0; i < 2; i++)
                Check(Digest(Path.Combine(orig, Names[i]), true) == hashes[i], "备份已变化，未覆盖。");
            var token = Token();
            string fresh = Path.Combine(Current, "After-" + token);
            string temp = Path.Combine(Current, "Restore-" + token);
            string archive = Path.Combine(Home, "Restored-" + token);
            Directory.CreateDirectory(fresh);
            Directory.CreateDirectory(temp);
            var plan = new List<Op>();
            for (int i = 0; i < 2; i++)
            {
                string n = Names[i], live = Path.Combine(Config, n);
                string copy = Path.Combine(temp, n);
                if (FileHere(live))
                {
                    string old = Digest(live, true);
                    if (old == hashes[i])
                        continue;
                    plan.Add(new Op(live, Path.Combine(fresh, n), old));
                }

                Duplicate(Path.Combine(orig, n), copy, hashes[i]);
                plan.Add(new Op(copy, live, hashes[i]));
            }

            Transact(plan, delegate
            {
                for (int i = 0; i < 2; i++)
                    Check(Digest(Path.Combine(Config, Names[i]), true) == hashes[i], "还原结果未通过校验。");
                Directory.Move(Current, archive);
            }, delegate
            {
            });
            return archive;
        }
    }
}
