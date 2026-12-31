using System;
using System.Collections.Generic;
using System.Text;

namespace ShakeCursor
{
    public sealed class ParsedAniData
    {
        public int DefaultJifRate { get; set; }
        public int[] StepDurationsMs { get; set; }
        public int[] StepFrameIndices { get; set; }
        public List<byte[]> IconBlobs { get; set; }

        public ParsedAniData()
        {
            DefaultJifRate = 6;
            StepDurationsMs = new int[0];
            StepFrameIndices = new int[0];
            IconBlobs = new List<byte[]>();
        }
    }

    public static class AniCursorParser
    {
        private const int DefaultJiffies = 6; // 6/60s = 100ms
        private const int MinFrameDurationMs = 16;

        public static int GetStepIndexAtMs(int[] stepDurationsMs, long elapsedMs)
        {
            if (stepDurationsMs == null || stepDurationsMs.Length <= 1)
            {
                return 0;
            }

            long totalMs = 0;
            for (int i = 0; i < stepDurationsMs.Length; i++)
            {
                int d = stepDurationsMs[i];
                totalMs += (d >= MinFrameDurationMs ? d : MinFrameDurationMs);
            }

            if (totalMs <= 0)
            {
                return 0;
            }

            long safeElapsed = elapsedMs >= 0 ? elapsedMs : 0;
            long pos = safeElapsed % totalMs;
            long acc = 0;
            for (int i = 0; i < stepDurationsMs.Length; i++)
            {
                int d = stepDurationsMs[i];
                int step = d >= MinFrameDurationMs ? d : MinFrameDurationMs;
                acc += step;
                if (pos < acc)
                {
                    return i;
                }
            }

            return 0;
        }

        public static ParsedAniData Parse(byte[] data)
        {
            if (data == null || data.Length < 12)
            {
                return null;
            }

            string riff = ReadFourCc(data, 0);
            string form = ReadFourCc(data, 8);
            if (riff != "RIFF" || form != "ACON")
            {
                return null;
            }

            uint riffSize = ReadUInt32Le(data, 4);
            long endLimit = Math.Min((long)data.Length, 8L + riffSize);
            if (endLimit < 12)
            {
                return null;
            }

            int defaultJifRate = DefaultJiffies;
            int[] rawRates = null;
            int[] rawSeq = null;
            List<byte[]> iconBlobs = new List<byte[]>();

            long pos = 12;
            while (pos + 8 <= endLimit)
            {
                string chunkId = ReadFourCc(data, (int)pos);
                uint chunkSize = ReadUInt32Le(data, (int)pos + 4);
                long payloadStart = pos + 8;
                long payloadEnd = payloadStart + chunkSize;

                if (payloadEnd > data.Length)
                {
                    break;
                }

                if (chunkId == "anih" && chunkSize >= 32)
                {
                    // ANIHEADER: cbSize(0), nFrames(4), nSteps(8), cx(12), cy(16), cBitCount(20), cPlanes(24), jifRate(28), flags(32)
                    uint jif = ReadUInt32Le(data, (int)payloadStart + 28);
                    if (jif > 0 && jif < 3600)
                    {
                        defaultJifRate = (int)jif;
                    }
                }
                else if (chunkId == "rate" && chunkSize >= 4)
                {
                    int count = (int)(chunkSize / 4);
                    rawRates = new int[count];
                    for (int i = 0; i < count; i++)
                    {
                        rawRates[i] = (int)ReadUInt32Le(data, (int)payloadStart + i * 4);
                    }
                }
                else if (chunkId == "seq " && chunkSize >= 4)
                {
                    int count = (int)(chunkSize / 4);
                    rawSeq = new int[count];
                    for (int i = 0; i < count; i++)
                    {
                        rawSeq[i] = (int)ReadUInt32Le(data, (int)payloadStart + i * 4);
                    }
                }
                else if (chunkId == "LIST" && chunkSize >= 4)
                {
                    string listType = ReadFourCc(data, (int)payloadStart);
                    if (listType == "fram")
                    {
                        ParseFrameList(data, payloadStart + 4, payloadEnd, iconBlobs);
                    }
                }

                // RIFF chunks are padded to even byte boundaries
                long nextPos = payloadEnd;
                if ((chunkSize & 1) == 1 && nextPos < data.Length)
                {
                    nextPos++;
                }
                pos = nextPos;
            }

            if (iconBlobs.Count == 0)
            {
                return null;
            }

            int frameCount = iconBlobs.Count;
            int stepCount = (rawSeq != null && rawSeq.Length > 0) ? rawSeq.Length : frameCount;
            int[] stepFrameIndices = new int[stepCount];
            int[] stepDurationsMs = new int[stepCount];

            for (int i = 0; i < stepCount; i++)
            {
                int frameIdx = (rawSeq != null && i < rawSeq.Length) ? rawSeq[i] : i;
                if (frameIdx < 0 || frameIdx >= frameCount)
                {
                    frameIdx = i % frameCount;
                }
                stepFrameIndices[i] = frameIdx;

                int jif = (rawRates != null && i < rawRates.Length) ? rawRates[i] : defaultJifRate;
                if (jif <= 0)
                {
                    jif = defaultJifRate > 0 ? defaultJifRate : DefaultJiffies;
                }

                int ms = (int)Math.Round(jif * (1000.0 / 60.0));
                if (ms < MinFrameDurationMs)
                {
                    ms = MinFrameDurationMs;
                }
                stepDurationsMs[i] = ms;
            }

            ParsedAniData parsed = new ParsedAniData();
            parsed.DefaultJifRate = defaultJifRate;
            parsed.StepDurationsMs = stepDurationsMs;
            parsed.StepFrameIndices = stepFrameIndices;
            parsed.IconBlobs = iconBlobs;
            return parsed;
        }

        private static void ParseFrameList(byte[] data, long start, long end, List<byte[]> iconBlobs)
        {
            long pos = start;
            while (pos + 8 <= end)
            {
                string subId = ReadFourCc(data, (int)pos);
                uint subSize = ReadUInt32Le(data, (int)pos + 4);
                long payloadStart = pos + 8;
                long payloadEnd = payloadStart + subSize;

                if (payloadEnd > data.Length)
                {
                    break;
                }

                if (subId == "icon" && subSize > 0)
                {
                    byte[] blob = new byte[subSize];
                    Buffer.BlockCopy(data, (int)payloadStart, blob, 0, (int)subSize);
                    iconBlobs.Add(blob);
                }

                long nextPos = payloadEnd;
                if ((subSize & 1) == 1 && nextPos < data.Length)
                {
                    nextPos++;
                }
                pos = nextPos;
            }
        }

        private static string ReadFourCc(byte[] data, int offset)
        {
            if (offset < 0 || offset + 4 > data.Length)
            {
                return string.Empty;
            }

            return Encoding.ASCII.GetString(data, offset, 4);
        }

        private static uint ReadUInt32Le(byte[] data, int offset)
        {
            return (uint)(
                data[offset] |
                (data[offset + 1] << 8) |
                (data[offset + 2] << 16) |
                (data[offset + 3] << 24));
        }
    }
}
