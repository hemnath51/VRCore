using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace VRCore.Authentication.Editor
{
    /// <summary>Runs the auth logic against a throw-away repository in the temp folder (never touches real users).</summary>
    [InitializeOnLoad]
    public static class AuthenticationSelfTest
    {
        private const string AutoRunKey = "VRCore.Auth.SelfTestAutoRun";

        static AuthenticationSelfTest()
        {
            if (SessionState.GetBool(AutoRunKey, false)) return;
            SessionState.SetBool(AutoRunKey, true);
            EditorApplication.delayCall += Run;
        }

        [MenuItem("Project Manager/Authentication/Run Self-Test")]
        public static void Run()
        {
            var sb = new StringBuilder("[Auth Self-Test]\n");
            int fails = 0;
            void Check(string name, bool ok) { sb.AppendLine((ok ? "PASS " : "FAIL ") + name); if (!ok) fails++; }

            string dir = Path.Combine(Path.GetTempPath(), "auth_test_" + System.Guid.NewGuid().ToString("N"));
            string file = Path.Combine(dir, "users.json");
            try
            {
                var repo = new JsonUserRepository(file);
                var mgr = AuthenticationManager.Create(repo);
                var svc = mgr.Service;

                Check("register weak password rejected", !svc.Register("Test User", "tester", "abc", "abc").Success);
                Check("register mismatch rejected", svc.Register("Test User", "tester", "Passw0rdX", "Passw0rdY").Error == AuthError.ValidationFailed);
                Check("register empty name rejected", !svc.Register("", "tester", "Passw0rdX", "Passw0rdX").Success);
                var reg = svc.Register("Test User", "tester", "Passw0rdX", "Passw0rdX");
                Check("register ok", reg.Success);
                Check("duplicate username rejected (case-insensitive)", svc.Register("Other", "TESTER", "Passw0rdX", "Passw0rdX").Error == AuthError.DuplicateUsername);

                string json = File.ReadAllText(file);
                Check("no plaintext password in file", !json.Contains("Passw0rdX"));
                Check("file has hash+salt", json.Contains("passwordHash") && json.Contains("passwordSalt"));
                Check("public copy has no hash", string.IsNullOrEmpty(reg.User.passwordHash) && string.IsNullOrEmpty(reg.User.passwordSalt));

                svc.Register("Second User", "second", "Passw0rdX", "Passw0rdX");
                var all = repo.GetAll();
                Check("unique salts per user", all[0].passwordSalt != all[1].passwordSalt && all[0].passwordHash != all[1].passwordHash);

                Check("login wrong password fails", svc.Login("tester", "wrongPass1").Error == AuthError.InvalidCredentials);
                Check("login unknown user fails", svc.Login("nobody", "Passw0rdX").Error == AuthError.InvalidCredentials);
                Check("login empty fails", !svc.Login("", "").Success);
                Check("no session after failures", !mgr.Session.IsAuthenticated);
                Check("login ok (case-insensitive username)", svc.Login("TESTER", "Passw0rdX").Success && mgr.Session.IsAuthenticated);
                Check("lastLogin updated", repo.FindByUsername("tester").LastLoginUtc.HasValue);
                Check("session valid", svc.ValidateSession(out _));

                string id = repo.FindByUsername("tester").userId;
                Check("disable", svc.SetStatus(id, AccountStatus.Disabled).Success);
                Check("session invalid after disable", !svc.ValidateSession(out _) && !mgr.Session.IsAuthenticated);
                Check("disabled login blocked", svc.Login("tester", "Passw0rdX").Error == AuthError.AccountDisabled);
                svc.SetStatus(id, AccountStatus.Active);
                Check("reset password", svc.ResetPassword(id, "NewPassw0rd", "NewPassw0rd").Success);
                Check("old password rejected", !svc.Login("tester", "Passw0rdX").Success);
                Check("new password works", svc.Login("tester", "NewPassw0rd").Success);
                svc.Logout();
                Check("logout clears session", !mgr.Session.IsAuthenticated);

                var admin = svc.CreateUser("Admin One", "admin1", "Adm1nPass", UserRole.Admin, AccountStatus.Active);
                Check("create admin", admin.Success);
                Check("cannot disable last admin", svc.SetStatus(admin.User.userId, AccountStatus.Disabled).Error == AuthError.LastAdmin);
                Check("cannot delete last admin", svc.DeleteUser(admin.User.userId).Error == AuthError.LastAdmin);

                var repo2 = new JsonUserRepository(file);
                Check("persisted across instances", repo2.GetAll().Count == 3);
                Check("delete user", svc.DeleteUser(id).Success);
                Check("other instance sees delete", repo2.FindByUsername("tester") == null);

                for (int i = 0; i < 5; i++) svc.Login("second", "bad" + i + "Aa1");
                Check("lockout after repeated failures", svc.Login("second", "Passw0rdX").Error == AuthError.LockedOut);

                File.WriteAllText(file, "{ not json ###");
                var repo3 = new JsonUserRepository(file);
                Check("corrupt file gives empty list without throwing", repo3.GetAll().Count == 0);
                Check("corrupt file quarantined", Directory.GetFiles(dir, "users.corrupt-*.json").Length == 1 && !string.IsNullOrEmpty(repo3.LastWarning));
                Check("register works after corruption", AuthenticationManager.Create(repo3).Service.Register("New Person", "newbie", "Passw0rdX", "Passw0rdX").Success);

                File.WriteAllText(file, "");
                Check("empty file ok", new JsonUserRepository(file).GetAll().Count == 0);
                File.WriteAllText(file, "{\"version\":1,\"users\":[{\"userId\":\"a\",\"username\":\"dup\",\"passwordHash\":\"x\",\"passwordSalt\":\"y\",\"hashIterations\":1},{\"userId\":\"b\",\"username\":\"DUP\",\"passwordHash\":\"x\",\"passwordSalt\":\"y\",\"hashIterations\":1},{\"userId\":\"c\",\"username\":\"\"}]}");
                Check("duplicate/invalid records dropped", new JsonUserRepository(file).GetAll().Count == 1);

                var badSvc = AuthenticationManager.Create(new JsonUserRepository(Path.Combine(file, "nested", "users.json"))).Service;
                Check("storage exception handled", badSvc.Register("A B", "abcd", "Passw0rdX", "Passw0rdX").Error == AuthError.StorageError);
            }
            catch (System.Exception e)
            {
                fails++;
                sb.AppendLine("EXCEPTION " + e);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }

            sb.AppendLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
            if (fails == 0) Debug.Log(sb.ToString()); else Debug.LogError(sb.ToString());
        }
    }
}
