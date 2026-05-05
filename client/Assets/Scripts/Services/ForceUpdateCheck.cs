using PenaltyPals.App;
using PenaltyPals.Data;

namespace PenaltyPals.Services
{
    public static class ForceUpdateCheck
    {
        public static bool IsRequired(TitleConfig config) =>
            config != null && VersionUtil.IsOlderThan(AppVersion.Current, config.forceUpdateBelow);
    }

    public static class VersionUtil
    {
        /// <summary>Compares major.minor only. False when either side can't be read.</summary>
        public static bool IsOlderThan(string version, string minimum)
        {
            if (!TryParse(version, out var major, out var minor) || !TryParse(minimum, out var minMajor, out var minMinor))
                return false;
            return major < minMajor || (major == minMajor && minor < minMinor);
        }

        private static bool TryParse(string value, out int major, out int minor)
        {
            major = minor = 0;
            if (string.IsNullOrEmpty(value))
                return false;
            var parts = value.Split('.');
            return parts.Length >= 2 && int.TryParse(parts[0], out major) && int.TryParse(parts[1], out minor);
        }
    }
}
