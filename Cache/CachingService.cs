using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace GitDiff.Cache
{
    public static class CachingService
    {
        public static async Task<CacheModel> GetCacheAsync()
        {
            if (!File.Exists(CachingKeys.FILE_NAME))
            {
                return new CacheModel();
            }

            var fileText = await File.ReadAllLinesAsync(CachingKeys.FILE_NAME);
            Dictionary<string, string> Values = [];
            foreach (var line in fileText)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                string[] lineValues = line.Split(CachingKeys.SEPARATOR);
                if (lineValues.Length < 2)
                    continue;
                Values[lineValues[0]] = lineValues[1];
            }
            CacheModel result = new();
            foreach (var kvp in Values)
            {
                switch (kvp.Key)
                {
                    case CachingKeys.PROJECT_FOLDER:
                        result.ProjectFolder = kvp.Value;
                        break;
                    case CachingKeys.BRANCH:
                        result.Branch = kvp.Value;
                        break;
                    case CachingKeys.FIRST_COMMIT:
                        result.FirstCommit = kvp.Value;
                        break;
                    case CachingKeys.SECOND_COMMIT:
                        result.SecondCommit = kvp.Value;
                        break;
                    case CachingKeys.OUTPUT_FOLDER:
                        result.OutputFolder = kvp.Value;
                        break;
                }
            }
            return result;
        }
        public static async Task SetCacheAsync(CacheModel model)
        {
            string filePath = CachingKeys.FILE_NAME;
            var text = WriteCacheString(model);
            await File.WriteAllLinesAsync(filePath, text);
        }
        private static List<string> WriteCacheString(CacheModel model)
        {
            List<string> result = [];
            result.Add($"{CachingKeys.PROJECT_FOLDER}{CachingKeys.SEPARATOR}{model.ProjectFolder}");
            result.Add($"{CachingKeys.BRANCH}{CachingKeys.SEPARATOR}{model.Branch}");
            result.Add($"{CachingKeys.FIRST_COMMIT}{CachingKeys.SEPARATOR}{model.FirstCommit}");
            result.Add($"{CachingKeys.SECOND_COMMIT}{CachingKeys.SEPARATOR}{model.SecondCommit}");
            result.Add($"{CachingKeys.OUTPUT_FOLDER}{CachingKeys.SEPARATOR}{model.OutputFolder}");
            return result;
        }
    }
}
