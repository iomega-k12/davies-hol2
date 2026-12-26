public static class EnvFile
{
    // Accepts "NAME=value" and "set NAME=value". Values in the file replace existing environment variables.
    public static void Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"No .env file found at {path}.");
        }

        foreach (string rawLine in File.ReadLines(path))
        {
            string line = rawLine.Trim();
            if (line.StartsWith("set ", StringComparison.OrdinalIgnoreCase))
            {
                line = line[4..].TrimStart();
            }

            int equals = line.IndexOf('=');
            if (equals <= 0 || line.StartsWith('#'))
            {
                continue;
            }

            Environment.SetEnvironmentVariable(line[..equals].Trim(), line[(equals + 1)..].Trim().Trim('"'));
        }
    }

    public static string Require(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"{name} is missing from .env.");
}
