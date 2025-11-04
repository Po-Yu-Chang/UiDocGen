using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UiDocGen.Core.Configuration;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace UiDocGen.Cli.Services
{
    /// <summary>
    /// 設定檔載入器 - 支援 YAML 和 JSON
    /// </summary>
    public class ConfigLoader
    {
        public Task<DocGenConfig> LoadAsync(string configPath)
        {
            if (!File.Exists(configPath))
            {
                throw new FileNotFoundException($"找不到設定檔: {configPath}");
            }

            var content = File.ReadAllText(configPath);
            var extension = Path.GetExtension(configPath).ToLowerInvariant();

            var result = extension switch
            {
                ".yaml" or ".yml" => LoadFromYaml(content),
                ".json" => LoadFromJson(content),
                _ => throw new NotSupportedException($"不支援的設定檔格式: {extension}")
            };

            return Task.FromResult(result);
        }

        private DocGenConfig LoadFromYaml(string yamlContent)
        {
            try
            {
                var deserializer = new DeserializerBuilder()
                    .WithNamingConvention(CamelCaseNamingConvention.Instance)
                    .Build();

                return deserializer.Deserialize<DocGenConfig>(yamlContent);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"YAML 設定檔解析失敗: {ex.Message}", ex);
            }
        }

        private DocGenConfig LoadFromJson(string jsonContent)
        {
            try
            {
                return JsonConvert.DeserializeObject<DocGenConfig>(jsonContent) ?? new DocGenConfig();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"JSON 設定檔解析失敗: {ex.Message}", ex);
            }
        }
    }
}