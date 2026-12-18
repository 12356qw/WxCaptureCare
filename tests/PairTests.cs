using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;

namespace WxCare
{
    // Test entry point. Build only with Store.cs, never include in the application.
    internal static class PairTests
    {
        static readonly string Base = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
        static readonly string[] Names =
        {
            "global_config",
            "global_config.crc"
        };
        static string run;
        static int passed, failures;
        sealed class Fixture
        {
            internal readonly PairStore store;
            internal readonly string dir;
            internal Action fault;
            internal Fixture(string name)
            {
                Assert(name.Length > 0 && name.All(c => Char.IsLetterOrDigit(c) || c == '-'), "invalid test case name");
                var root = Path.Combine(run, (passed + failures).ToString("D2"));
                Assert(!Directory.Exists(root) && !File.Exists(root), "test case already exists");
                dir = Path.Combine(root, "config");
                Directory.CreateDirectory(dir);
                PairStore.CleanDir(dir);
                store = new PairStore(dir, delegate
                {
                    if (fault != null)
                        fault();
                });
                Assert(String.Equals(Path.GetDirectoryName(store.Home), Path.GetDirectoryName(dir), StringComparison.OrdinalIgnoreCase), "backup outside test case");
                Assert(PairStore.Names.SequenceEqual(Names), "unexpected input names");
                for (int i = 0; i < 2; i++)
                    Put(i, Old(i));
                File.WriteAllText(Path.Combine(dir, "unrelated.txt"), "untouched");
            }

            internal string Live(int i)
            {
                return Path.Combine(dir, Names[i]);
            }

            internal string Backup(int i)
            {
                return Path.Combine(store.Current, "Original", Names[i]);
            }

            internal void Put(int i, string value)
            {
                File.WriteAllText(Live(i), value, new UTF8Encoding(false));
            }

            internal bool Is(int i, string value)
            {
                return File.Exists(Live(i)) && File.ReadAllText(Live(i)) == value;
            }

            internal void Intact()
            {
                Assert(store.PairPresent() && Is(0, Old(0)) && Is(1, Old(1)), "originals not intact");
            }

            internal void Pending()
            {
                Assert(store.HasCurrent(), "missing Current");
                var manifest = File.ReadAllLines(Path.Combine(store.Current, "sha256.txt"));
                Assert(manifest.Length == 2, "invalid manifest size");
                for (int i = 0; i < 2; i++)
                {
                    Assert(File.ReadAllText(Backup(i)) == Old(i), "backup content mismatch " + i);
                    using (var sha = SHA256.Create())
                    {
                        string expected = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Old(i)))).Replace("-", "");
                        Assert(expected == manifest[i], "backup SHA mismatch " + i);
                    }
                }
            }

            internal void Begin()
            {
                Assert(!store.HasCurrent(), "expected clean fixture");
                Intact();
                store.Reset();
                Pending();
                for (int i = 0; i < 2; i++)
                {
                    Assert(!File.Exists(Live(i)) && File.ReadAllText(Path.Combine(store.Current, "Parked", Names[i])) == Old(i), "reset failed " + i);
                }
            }

            internal void Finish(int freshMask)
            {
                string archive = store.Restore();
                Assert(!store.HasCurrent() && Directory.Exists(archive), "restore did not archive");
                Intact();
                for (int i = 0; i < 2; i++)
                {
                    Assert(File.ReadAllText(Path.Combine(archive, "Original", Names[i])) == Old(i), "original not archived");
                    if ((freshMask & (1 << i)) != 0)
                    {
                        int index = i;
                        Assert(Directory.GetDirectories(archive, "After-*").Any(d => File.Exists(Path.Combine(d, Names[index])) && File.ReadAllText(Path.Combine(d, Names[index])) == New(index)), "missing newly generated file " + i);
                    }
                }
            }
        }

        static string Old(int i)
        {
            return "synthetic ORIGINAL " + i + "\0\r\n测试";
        }

        static string New(int i)
        {
            return "synthetic NEW " + i;
        }

        static void Assert(bool ok, string message)
        {
            if (!ok)
                throw new Exception(message);
        }

        static void Blocked(Action attempt)
        {
            try
            {
                attempt();
            }
            catch (IOException)
            {
                return;
            }
            catch (InvalidOperationException)
            {
                return;
            }

            throw new Exception("expected operation to stop");
        }

        static void Case(string name, Action<Fixture> body)
        {
            try
            {
                var f = new Fixture(name);
                body(f);
                Assert(File.ReadAllText(Path.Combine(f.dir, "unrelated.txt")) == "untouched", "unrelated file modified");
                Console.WriteLine("PASS " + name);
                passed++;
            }
            catch (Exception e)
            {
                Console.WriteLine("FAIL " + name + " " + e);
                failures++;
            }
        }

        static void ResetFault(Fixture f, bool persistent)
        {
            bool fired = false;
            f.fault = delegate
            {
                if ((persistent && fired) || (!fired && !File.Exists(f.Live(0)) && File.Exists(f.Live(1))))
                {
                    fired = true;
                    throw new IOException("simulated stop between moves");
                }
            };
            Blocked(f.store.Reset);
            f.fault = null;
            Assert(fired, "fault not reached");
            if (persistent)
            {
                f.Pending();
                Blocked(f.store.Reset);
                f.Finish(0);
            }
            else
            {
                f.Intact();
                Assert(!f.store.HasCurrent(), "failed reset left uncommitted Current");
            }

            f.Begin();
            f.Finish(0);
        }

        static void RestoreFault(Fixture f, bool persistent)
        {
            f.Begin();
            f.Put(0, New(0));
            f.Put(1, New(1));
            bool fired = false;
            f.fault = delegate
            {
                if ((persistent && fired) || (!fired && f.Is(0, Old(0)) && f.Is(1, New(1))))
                {
                    fired = true;
                    throw new IOException("simulated interruption during restore");
                }
            };
            Blocked(delegate
            {
                f.store.Restore();
            });
            f.fault = null;
            Assert(fired, "restore fault not reached");
            f.Pending();
            if (!persistent)
                Assert(f.Is(0, New(0)) && f.Is(1, New(1)), "restore failed to roll back");
            f.Finish(3);
        }

        public static int Main()
        {
            try
            {
                Assert(Base.Length <= 90,"Extract repository to a shorter local path to run the isolated tests.");
                PairStore.CleanDir(Base);
                run = Path.Combine(Base, ".test-run-" + Guid.NewGuid().ToString("N").Substring(0, 12));
                Assert(!Directory.Exists(run) && !File.Exists(run), "unexpected existing test location");
                Directory.CreateDirectory(run);
                PairStore.CleanDir(run);
                Console.WriteLine("Synthetic test data: " + run);
                for (int mask = 0; mask <= 3; mask++)
                {
                    int m = mask;
                    Case("rebuild-mask-" + m, delegate (Fixture f)
                    {
                        f.Begin();
                        for (int i = 0; i < 2; i++)
                            if ((m & (1 << i)) != 0)
                                f.Put(i, New(i));
                        f.Finish(m);
                    });
                }

                Case("repeat-and-reuse", delegate (Fixture f)
                {
                    Blocked(delegate
                    {
                        f.store.Restore();
                    });
                    f.Begin();
                    f.Put(0, New(0));
                    f.Put(1, New(1));
                    Blocked(f.store.Reset);
                    f.Pending();
                    Assert(f.Is(0, New(0)) && f.Is(1, New(1)), "second reset touched files");
                    f.Finish(3);
                    Blocked(delegate
                    {
                        f.store.Restore();
                    });
                    f.Begin();
                    f.Finish(0);
                    Assert(Directory.GetDirectories(f.store.Home, "Restored-*").Length == 2, "old archive replaced");
                });
                Case("missing-both", delegate (Fixture f)
                {
                    for (int i = 0; i < 2; i++)
                        File.Move(f.Live(i), f.Live(i) + ".absent");
                    Assert(!f.store.PairPresent() && !f.store.HasCurrent(), "fresh empty config misdetected");
                    Blocked(f.store.Reset);
                    Blocked(delegate
                    {
                        f.store.Restore();
                    });
                    Assert(!f.store.HasCurrent(), "empty inputs created a pending backup");
                    for (int i = 0; i < 2; i++)
                        Assert(!File.Exists(f.Live(i)) && File.ReadAllText(f.Live(i) + ".absent") == Old(i), "missing input recreated or displaced");
                });
                Case("missing-file", delegate (Fixture f)
                {
                    File.Move(f.Live(1), f.Live(1) + ".absent");
                    Blocked(f.store.Reset);
                    Assert(!f.store.HasCurrent() && f.Is(0, Old(0)) && !File.Exists(f.Live(1)), "missing input changed");
                });
                Case("empty-file", delegate (Fixture f)
                {
                    f.Put(0, "");
                    Blocked(f.store.Reset);
                    Assert(!f.store.HasCurrent() && f.Is(0, "") && f.Is(1, Old(1)), "empty input changed");
                });
                Case("locked-reset", delegate (Fixture f)
                {
                    using (var held = File.Open(f.Live(1), FileMode.Open, FileAccess.Read, FileShare.None))
                        Blocked(f.store.Reset);
                    f.Intact();
                    Assert(!f.store.HasCurrent(), "locked reset created Current");
                });
                Case("locked-restore", delegate (Fixture f)
                {
                    f.Begin();
                    f.Put(0, New(0));
                    f.Put(1, New(1));
                    using (var held = File.Open(f.Live(1), FileMode.Open, FileAccess.Read, FileShare.None))
                        Blocked(delegate
                        {
                            f.store.Restore();
                        });
                    Assert(f.Is(0, New(0)) && f.Is(1, New(1)), "locked restore changed files");
                    f.Pending();
                    f.Finish(3);
                });
                Case("damaged-backup", delegate (Fixture f)
                {
                    f.Begin();
                    f.Put(0, New(0));
                    File.AppendAllText(f.Backup(1), "damaged");
                    Blocked(delegate
                    {
                        f.store.Restore();
                    });
                    Assert(f.store.HasCurrent() && f.Is(0, New(0)) && !File.Exists(f.Live(1)), "damaged backup accepted");
                });
                Case("bad-manifest", delegate (Fixture f)
                {
                    f.Begin();
                    File.WriteAllText(Path.Combine(f.store.Current, "sha256.txt"), "tamper");
                    Blocked(delegate
                    {
                        f.store.Restore();
                    });
                    Assert(f.store.HasCurrent() && !File.Exists(f.Live(0)) && !File.Exists(f.Live(1)), "bad manifest accepted");
                });
                Case("guard-refusal", delegate (Fixture f)
                {
                    f.fault = delegate
                    {
                        throw new InvalidOperationException("not closed");
                    };
                    Blocked(f.store.Reset);
                    f.Intact();
                    Assert(!f.store.HasCurrent(), "guard refusal created backup");
                });
                Case("reset-rollback", delegate (Fixture f)
                {
                    ResetFault(f, false);
                });
                Case("reset-interruption-retry", delegate (Fixture f)
                {
                    ResetFault(f, true);
                });
                Case("restore-rollback", delegate (Fixture f)
                {
                    RestoreFault(f, false);
                });
                Case("restore-interruption-retry", delegate (Fixture f)
                {
                    RestoreFault(f, true);
                });
                Case("invalid-root", delegate (Fixture f)
                {
                    Blocked(delegate
                    {
                        Client.SelectRoot(f.dir);
                    });
                    Assert(Client.Store == null, "invalid root was accepted");
                    f.Intact();
                });
                Case("valid-root-selection", delegate (Fixture f)
                {
                    string x = Path.Combine(f.dir, "xwechat_files"), c = Path.Combine(x, "all_users", "config");
                    Directory.CreateDirectory(c);
                    foreach (var n in Names)
                        File.WriteAllText(Path.Combine(c, n), "example");
                    Client.SelectRoot(x);
                    Assert(Client.Store.Config == c && !Client.Store.HasCurrent(), "expected synthetic root");
                    Client.CheckLocation();
                    Client.Store = null;
                });
                Case("restore-detection-without-live-pair", delegate (Fixture f)
                {
                    string x = Path.Combine(f.dir, "xwechat_files"), c = Path.Combine(x, "all_users", "config");
                    Directory.CreateDirectory(c);
                    foreach (var n in Names)
                        File.WriteAllText(Path.Combine(c, n), "test");
                    var store = new PairStore(c, delegate
                    {
                    });
                    store.Reset();
                    Client.SelectRoot(x);
                    Assert(!Client.Store.PairPresent() && Client.Store.HasCurrent(), "cannot select interrupted data root");
                    store.Restore();
                    Client.Store = null;
                });
                Case("unrecognized-installation", delegate (Fixture f)
                {
                    string exe = Path.Combine(f.dir, "Weixin.exe");
                    Directory.CreateDirectory(Path.Combine(f.dir, Client.Target));
                    File.WriteAllText(exe, "placeholder");
                    Blocked(delegate
                    {
                        Client.SelectExe(exe);
                    });
                    Assert(Client.Exe.Length == 0, "accepted fake program");
                });
                Case("unknown-window-state", delegate (Fixture f)
                {
                    var list = new System.Collections.Generic.List<Client.Row>
                    {
                        new Client.Row
                        {
                            Flag = null
                        }
                    };
                    Assert(!Client.State(list, true).Contains("0x00"), "failed read reported zero");
                    list.Add(new Client.Row { Flag = 0 });
                    list.Add(new Client.Row { Flag = 17 });
                    Assert(Client.State(list, true).Contains("0x11"), "ignored protected window");
                });
                Case("insufficient-path-budget", delegate (Fixture f)
                {
                    Blocked(delegate { PairStore.CheckLength(new string('x', 171)); });
                    f.Intact();
                });
                Console.WriteLine("Passed " + passed + " / " + (passed + failures));
                return failures == 0 ? 0 : 1;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                return 1;
            }
        }
    }
}
