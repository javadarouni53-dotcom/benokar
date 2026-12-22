using DaftarMan.Data;
using DaftarMan.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

var test=args.Contains("--self-test");
var path=test?":memory:":args.Where(a=>!a.StartsWith("--")).SingleOrDefault();
if(!test && (string.IsNullOrEmpty(path)||!File.Exists(path))){Console.Error.WriteLine("Existing database not found. No changes made.");return 1;}
var services=new ServiceCollection();services.AddLogging();services.AddDataProtection().UseEphemeralDataProtectionProvider();
var connection=new Microsoft.Data.Sqlite.SqliteConnection(test?"Data Source=:memory:":new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder{DataSource=Path.GetFullPath(path!),Mode=Microsoft.Data.Sqlite.SqliteOpenMode.ReadWrite}.ToString());
await connection.OpenAsync();
services.AddDbContext<AppDb>(o=>o.UseSqlite(connection));
services.AddIdentityCore<Person>(o=>o.Password.RequiredLength=10).AddRoles<IdentityRole>().AddEntityFrameworkStores<AppDb>().AddDefaultTokenProviders();
using var provider=services.BuildServiceProvider();using var scope=provider.CreateScope();
var db=scope.ServiceProvider.GetRequiredService<AppDb>();var users=scope.ServiceProvider.GetRequiredService<UserManager<Person>>();
if(test){await db.Database.EnsureCreatedAsync();var created=await users.CreateAsync(new Person{UserName="admin",DisplayName="Admin"},"OldPassword!2026");if(!created.Succeeded)throw new Exception("Fixture failed");}
var admin=await users.FindByNameAsync("admin");if(admin==null){Console.Error.WriteLine("admin does not exist. No changes made.");return 1;}
if(!test && !await users.IsInRoleAsync(admin,"Admin")){Console.Error.WriteLine("The selected account is not an administrator. No changes made.");return 1;}
string ReadSecret(){var result=new System.Text.StringBuilder();while(true){var k=Console.ReadKey(true);if(k.Key==ConsoleKey.Enter){Console.WriteLine();return result.ToString();}if(k.Key==ConsoleKey.Escape)throw new OperationCanceledException();if(k.Key==ConsoleKey.Backspace){if(result.Length>0)result.Length--;}else if(!char.IsControl(k.KeyChar))result.Append(k.KeyChar);}}
Console.WriteLine(test?"Testing recovery against an in-memory database.":"Database: "+Path.GetFullPath(path!));
Console.WriteLine("Reset admin only. Tasks and other users remain unchanged. Esc cancels.");
string password;
try {if(test)password="NewPassword!2026";else if(args.Contains("--generate"))password="Adm!7"+Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();else{Console.Write("New password (10+ characters, upper/lowercase, digit, symbol): ");password=ReadSecret();Console.Write("Repeat new password: ");if(password!=ReadSecret()){Console.Error.WriteLine("Passwords differ. No changes made.");return 1;}}}
catch(OperationCanceledException){Console.WriteLine("Cancelled. No changes made.");return 1;}
await using var transaction=await db.Database.BeginTransactionAsync();
var token=await users.GeneratePasswordResetTokenAsync(admin);
var reset=await users.ResetPasswordAsync(admin,token,password);
if(!reset.Succeeded){Console.Error.WriteLine(string.Join(Environment.NewLine,reset.Errors.Select(e=>e.Description)));return 1;}
var attempts=await users.ResetAccessFailedCountAsync(admin);var unlock=await users.SetLockoutEndDateAsync(admin,null);
if(!attempts.Succeeded||!unlock.Succeeded)throw new Exception("Could not unlock account; transaction rolled back.");
if(!await users.CheckPasswordAsync(admin,password))throw new Exception("New password verification failed; transaction rolled back.");
await transaction.CommitAsync();
if(test && await users.CheckPasswordAsync(admin,"OldPassword!2026"))throw new Exception("Old password remains valid.");
Console.WriteLine("SUCCESS: admin password reset and account unlocked. Sign in at http://localhost:5080/Account/Login.");
if(args.Contains("--generate"))Console.WriteLine("TEMPORARY_PASSWORD="+password);
return 0;
