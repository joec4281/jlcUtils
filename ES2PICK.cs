// ES2PICK
// Everything Search 2 Pick List
// This is called from C2P.BTM 
public partial class jlcUtils 
{
	public int ES2PICK(StringBuilder args)
	{
		string mask = args.ToString().Trim();

		if (string.IsNullOrEmpty(mask))
		{
			Console.Error.WriteLine("Usage: ES2PICK file-mask");
			return 1;
		}

		try
		{
			string escapedMask = mask.Replace("\"", "\"\"");
			string output = TakeCommand.PluginHost.InvokeCommand(
				"everything /f \"" + escapedMask + "\"");

			string[] paths = output.Split(
				new[] { "\r\n", "\n", "\r" },
				StringSplitOptions.RemoveEmptyEntries);

			foreach (string path in paths)
			{
				try
				{
					string date = File.GetLastWriteTime(path).ToString("yyyy-MM-dd");

					NativeStdout.WriteLine(date + " " + path);
				}
				catch (Exception ex)
				{
					Console.Error.WriteLine(
						"ES2PICK: Cannot get date for \"" + path + "\": " + ex.Message);
				}
			}

			return 0;
		}
		catch (InvalidOperationException ex)
		{
			Console.Error.WriteLine("ES2PICK: " + ex.Message);
			return 1;
		}
	}
}
