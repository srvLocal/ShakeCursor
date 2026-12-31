using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace ShakeCursor
{
    public sealed class UpdateCheckResult
    {
        public bool Success { get; set; }
        public bool UpdateAvailable { get; set; }
        public string LatestVersion { get; set; }
        public string ReleaseUrl { get; set; }
        public string DirectDownloadUrl { get; set; }
        public string ErrorMessage { get; set; }
    }

    public static class UpdateChecker
    {
        private const string ReleasesApiUrl = "https://api.github.com/repos/SystemFix/ShakeCursor/releases/latest";
        private const int RequestTimeoutMs = 6000;

        public static bool TryParseVersion(string raw, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            string cleaned = raw.Trim();
            if (cleaned.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned.Substring(1);
            }

            int dashIdx = cleaned.IndexOf('-');
            if (dashIdx >= 0)
            {
                cleaned = cleaned.Substring(0, dashIdx);
            }

            int plusIdx = cleaned.IndexOf('+');
            if (plusIdx >= 0)
            {
                cleaned = cleaned.Substring(0, plusIdx);
            }

            string[] parts = cleaned.Split('.');
            if (parts.Length < 2 || parts.Length > 4)
            {
                return false;
            }

            int[] nums = new int[4];
            for (int i = 0; i < parts.Length; i++)
            {
                int n;
                if (!int.TryParse(parts[i], out n) || n < 0)
                {
                    return false;
                }
                nums[i] = n;
            }

            version = new Version(nums[0], nums[1], nums[2], nums[3]);
            return true;
        }

        public static bool IsNewerVersion(string currentVersion, string latestTag)
        {
            Version current;
            Version latest;
            if (!TryParseVersion(currentVersion, out current) || !TryParseVersion(latestTag, out latest))
            {
                return false;
            }

            return latest.CompareTo(current) > 0;
        }

        public static string ExtractJsonStringField(string json, string fieldName)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(fieldName))
            {
                return null;
            }

            string pattern = "\"" + Regex.Escape(fieldName) + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"";
            Match match = Regex.Match(json, pattern, RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                return null;
            }

            return match.Groups[1].Value.Replace("\\/", "/").Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        public static string ExtractAssetDownloadUrl(string json, bool preferPortable, string fallbackReleaseUrl)
        {
            if (string.IsNullOrEmpty(json))
            {
                return fallbackReleaseUrl;
            }

            string preferredName = preferPortable ? "ShakeCursor.exe" : "ShakeCursor-Setup.exe";
            string secondaryName = preferPortable ? "ShakeCursor-Setup.exe" : "ShakeCursor.exe";

            string pattern = "\"browser_download_url\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"";
            MatchCollection matches = Regex.Matches(json, pattern, RegexOptions.IgnoreCase);

            string preferredMatch = null;
            string secondaryMatch = null;

            for (int i = 0; i < matches.Count; i++)
            {
                string rawUrl = matches[i].Groups[1].Value.Replace("\\/", "/").Replace("\\\"", "\"").Replace("\\\\", "\\");
                string cleanPath = rawUrl;
                int qIdx = cleanPath.IndexOf('?');
                if (qIdx >= 0)
                {
                    cleanPath = cleanPath.Substring(0, qIdx);
                }

                if (cleanPath.EndsWith("/" + preferredName, StringComparison.OrdinalIgnoreCase))
                {
                    preferredMatch = rawUrl;
                    break;
                }
                if (secondaryMatch == null && cleanPath.EndsWith("/" + secondaryName, StringComparison.OrdinalIgnoreCase))
                {
                    secondaryMatch = rawUrl;
                }
            }

            if (!string.IsNullOrEmpty(preferredMatch))
            {
                return preferredMatch;
            }
            if (!string.IsNullOrEmpty(secondaryMatch))
            {
                return secondaryMatch;
            }

            return fallbackReleaseUrl;
        }

        public static void CheckAsync(string currentVersion, Action<UpdateCheckResult> callback)
        {
            CheckAsync(currentVersion, false, callback);
        }

        public static void CheckAsync(string currentVersion, bool preferPortable, Action<UpdateCheckResult> callback)
        {
            if (callback == null)
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateCheckResult result = CheckSync(currentVersion, preferPortable);
                callback(result);
            });
        }

        private static UpdateCheckResult CheckSync(string currentVersion, bool preferPortable)
        {
            UpdateCheckResult result = new UpdateCheckResult();
            try
            {
                // Ensure TLS 1.2 on .NET Framework 4.8
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(ReleasesApiUrl);
                request.Method = "GET";
                request.UserAgent = "ShakeCursor/" + (currentVersion ?? "1.0.0");
                request.Accept = "application/vnd.github+json";
                request.Timeout = RequestTimeoutMs;
                request.ReadWriteTimeout = RequestTimeoutMs;

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                {
                    if (stream == null)
                    {
                        result.ErrorMessage = "Empty response";
                        return result;
                    }

                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        string json = reader.ReadToEnd();
                        string tagName = ExtractJsonStringField(json, "tag_name");
                        string htmlUrl = ExtractJsonStringField(json, "html_url");

                        if (string.IsNullOrEmpty(tagName))
                        {
                            result.ErrorMessage = "Missing release tag";
                            return result;
                        }

                        result.Success = true;
                        result.LatestVersion = tagName;
                        result.ReleaseUrl = string.IsNullOrEmpty(htmlUrl)
                            ? "https://github.com/SystemFix/ShakeCursor/releases"
                            : htmlUrl;
                        result.DirectDownloadUrl = ExtractAssetDownloadUrl(json, preferPortable, result.ReleaseUrl);
                        result.UpdateAvailable = IsNewerVersion(currentVersion, tagName);
                        return result;
                    }
                }
            }
            catch (WebException ex)
            {
                result.ErrorMessage = ex.Message;
                return result;
            }
            catch (Exception ex)
            {
                AppLogger.LogError("UpdateChecker", ex);
                result.ErrorMessage = ex.Message;
                return result;
            }
        }
    }
}
