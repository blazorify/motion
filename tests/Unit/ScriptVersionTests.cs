using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Blazorify.Motion.Tests.Unit {
	/// <summary>
	/// The address the starter loads the script from.
	/// </summary>
	public class ScriptVersionTests {
		/// <summary>
		/// The starter names the script it was written with, so after an upgrade no browser pairs the new starter with an
		/// old script it had kept. Changing motion.js means changing the version in Blazorify.Motion.lib.module.js to the
		/// one this test expects.
		/// </summary>
		[Fact]
		public void Starter_NamesTheScriptItWasWrittenWith() {
			var folder = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "wwwroot");
			var script = File.ReadAllText(Path.Combine(folder, "motion.js")).ReplaceLineEndings("\n");
			var version = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(script)))[..10];

			Assert.Contains($"const version = '{version}';", File.ReadAllText(Path.Combine(folder, "Blazorify.Motion.lib.module.js")));
		}
	}
}
