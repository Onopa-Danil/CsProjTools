using System.Text;
using System.Text.RegularExpressions;

namespace Net3Deleter
{
    class Program
    {
        static async Task Main(string[] args)
        {
            string repositoryPath = /*args.Length > 0 ? args[0] : Directory.GetCurrentDirectory()*/ "C:\\Rep\\geometa";
            
            Console.WriteLine($"Поиск csproj файлов в репозитории: {repositoryPath}");
            
            var csprojFiles = Directory.GetFiles(repositoryPath, "*.csproj", SearchOption.AllDirectories);
            Console.WriteLine($"Найдено {csprojFiles.Length} csproj файлов");
            
            foreach (var csprojFile in csprojFiles)
            {
                await UpdateCsprojFile(csprojFile);
            }
            
            Console.WriteLine("Обработка завершена!");
        }
        
        static async Task UpdateCsprojFile(string filePath)
        {
            try
            {
                string content = await File.ReadAllTextAsync(filePath);
                string originalContent = content;
                
                // Паттерны для поиска TargetFramework и TargetFrameworks
                var patterns = new[]
                {
                    //"<TargetFramework>([^<]+)</TargetFramework>",
                    "<TargetFrameworks>([^<]+)</TargetFrameworks>",
                    //"<TargetFrameworkForPack>([^<]+)</TargetFrameworkForPack>"
                };
                
                bool wasModified = false;
                
                foreach (string pattern in patterns)
                {
                    content = Regex.Replace(content, pattern, match =>
                    {
                        string frameworkValue = match.Groups[1].Value;
                        
                        // Разделяем значения, если это несколько фреймворков (для TargetFrameworks)
                        var sortedFrameworks = frameworkValue.Split(';')
                            .Select(f => f.Trim())
                            .Where(f => !string.IsNullOrEmpty(f))
                            .ToList();
                        
                        bool modified = false;
                        var updatedFrameworks = new List<string>(sortedFrameworks.Count);
                        
                        for (int i = 0; i < sortedFrameworks.Count; i++)
                        {
                            Console.WriteLine(sortedFrameworks[i]);
                            var framework = sortedFrameworks[i];
                            
                            if (IsNetCore3(framework))
                            {
                                Console.WriteLine($"Удаление: {framework} в файле {Path.GetFileName(filePath)}");
                                modified = true;
                            }
                            else
                            {
                                updatedFrameworks.Add(framework);
                            }
                        }
                        
                        if (modified)
                        {
                            if (updatedFrameworks.Count == 1)
                            {
                                // Если остался только один фреймворк, меняем на TargetFramework
                                string newValue2 = updatedFrameworks[0];
                                wasModified = true;
                                return $"<TargetFramework>{newValue2}</TargetFramework>";
                            }
                            wasModified = true;
                            string newValue = string.Join(";", updatedFrameworks);
                            return match.Value.Replace(frameworkValue, newValue);
                        }
                        
                        return match.Value;
                    });
                }
                
                if (wasModified && content != originalContent)
                {
                    await File.WriteAllTextAsync(filePath, content, Encoding.UTF8);
                    Console.WriteLine($"Файл обновлен: {filePath}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обработке файла {filePath}: {ex.Message}");
            }
        }
        
        static bool IsNetCore3(string framework)
        {
            // Приводим к нижнему регистру для удобства сравнения
            string lowerFramework = framework.ToLowerInvariant();
            
            if (lowerFramework.StartsWith("net3") || 
                lowerFramework.StartsWith("netcoreapp3") || 
                lowerFramework.StartsWith("netframework3"))
            {
                return true;
            }

            return false;
        }
    }
}