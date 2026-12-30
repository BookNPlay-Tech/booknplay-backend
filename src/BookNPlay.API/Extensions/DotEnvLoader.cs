namespace BookNPlay.API.Extensions;

public static class DotEnvLoader
{
    public static void Load()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());

        for (var depth = 0; directory is not null && depth < 5; depth++, directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, ".env");
            if (File.Exists(path))
            {
                foreach (var entry in File.ReadLines(path))
                {
                    var line = entry.Trim();
                    if (line.Length == 0 || line.StartsWith('#')) continue;

                    var separator = line.IndexOf('=');
                    if (separator <= 0) continue;

                    var key = line[..separator].Trim();
                    if (key.Length == 0 || Environment.GetEnvironmentVariable(key) is not null) continue;

                    var value = line[(separator + 1)..].Trim();
                    if (value.Length >= 2 && value[0] == value[^1] && value[0] is '"' or '\'')
                        value = value[1..^1];

                    Environment.SetEnvironmentVariable(key, value);
                }

                return;
            }

            if (File.Exists(Path.Combine(directory.FullName, "BookNPlay.sln"))) return;
        }
    }
}
