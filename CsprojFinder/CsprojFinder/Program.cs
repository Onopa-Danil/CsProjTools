using System.Text;
using System.Text.RegularExpressions;

namespace UpdateNetVersions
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
                    //"<TargetFrameworks>([^<]+)</TargetFrameworks>",
                    "<TargetFrameworkForPack>([^<]+)</TargetFrameworkForPack>"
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
                            .OrderBy(f => f, FrameworkVersionComparer.GetComparer()).ToList();
                        
                        bool modified = false;
                        var updatedFrameworks = new List<string>(sortedFrameworks.Count);
                        if (sortedFrameworks.Count > 1)
                        {
                            //var equals = FrameworkVersionComparer.ParseFrameworkVersion(sortedFrameworks[0]).Equals(new Version(0, 0));
                           // if (equals)
                                return match.Value;
                        }
                        for (int i = 0; i < sortedFrameworks.Count; i++)
                        {
                            Console.WriteLine(sortedFrameworks[i]);
                            var framework = sortedFrameworks[i];
                            if (i != sortedFrameworks.Count - 1)
                            {
                                updatedFrameworks.Add(framework);
                                continue;
                            }
                            if (ShouldUpdateFramework(framework))
                            {
                                Console.WriteLine($"Обновление: {framework} -> net8.0 в файле {Path.GetFileName(filePath)}");
                                updatedFrameworks.Add("net8.0");
                                modified = true;
                            }
                            else
                            {
                                updatedFrameworks.Add(framework);
                            }
                        }
                        
                        if (modified)
                        {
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
        
        static bool ShouldUpdateFramework(string framework)
        {
            // Приводим к нижнему регистру для удобства сравнения
            string lowerFramework = framework.ToLowerInvariant();
            
            // Не обновляем .NET 9.0 и новее
            if (lowerFramework.StartsWith("net9.") || 
                lowerFramework.StartsWith("net10") || 
                lowerFramework.StartsWith("net11") /*|| // net10.0, net11.0 и т.д.
                lowerFramework.StartsWith("net2") ||
                lowerFramework.StartsWith("net3") ||
                lowerFramework.StartsWith("net4") ||
                lowerFramework.StartsWith("net5") ||
                lowerFramework.StartsWith("net6") ||
                lowerFramework.StartsWith("net7")*/)
            {
                return false;
            }
            
            // Обновляем все старые версии
            if (/*lowerFramework.StartsWith("netcoreapp") || 
                lowerFramework.StartsWith("netstandard") ||
                lowerFramework.StartsWith("netframework") ||
                lowerFramework.StartsWith("net4") ||
                lowerFramework.StartsWith("net3") ||
                lowerFramework.StartsWith("net2") ||
                lowerFramework.StartsWith("net1") ||
                lowerFramework.StartsWith("net5") ||
                lowerFramework.StartsWith("net6") ||
                lowerFramework.StartsWith("net7") ||*/
                lowerFramework.StartsWith("net8.0")) // Если уже net8.0, не трогаем
            {
                return false;
            }
            
            /*// Обновляем net8.0 и старее, но не net9.0+
            return lowerFramework.StartsWith("net") && 
                   !lowerFramework.StartsWith("net9.") &&
                   !lowerFramework.StartsWith("net1") &&
                   !lowerFramework.StartsWith("net2") &&
                   !lowerFramework.StartsWith("net3") &&
                   !lowerFramework.StartsWith("net4");*/

            return true;
        }
    }
}

class FrameworkVersionComparer : IComparer<string>
{
    private static FrameworkVersionComparer _instance = new();
    
    public int Compare(string x, string y)
    {
        var versionX = ParseFrameworkVersion(x);
        var versionY = ParseFrameworkVersion(y);
        
        return versionX.CompareTo(versionY);
    }

    public static FrameworkVersionComparer GetComparer()
    {
        return _instance;
    }
    
    public static Version ParseFrameworkVersion(string framework)
    {
        try
        {
            string lower = framework.ToLowerInvariant();
            
            if (lower.StartsWith("netcoreapp"))
            {
                string versionStr = lower.Replace("netcoreapp", "");
                return new Version(versionStr);
            }
            if (lower.StartsWith("netstandard"))
            {
                string versionStr = lower.Replace("netstandard", "");
                return new Version(versionStr);
            }
            if (lower.StartsWith("netframework"))
            {
                throw new ApplicationException();
                /*string versionStr = lower.Replace("netframework", "");
                return new Version(versionStr);*/
            }
            if (lower.StartsWith("net"))
            {
                string versionStr = lower.Replace("net", "");
                if (versionStr.Contains('.'))
                {
                    return new Version(versionStr);
                }
                int version = Convert.ToInt32(versionStr);
                if (version >= 20)
                    return new Version(0, 0);
                // Для формата net5.0, net6.0 и т.д.
                return new Version($"{versionStr}.0");
                
            }
            
            return new Version(0, 0);
        }
        catch
        {
            return new Version(0, 0);
        }
    }
}


/*using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

class CsprojFinder
{
    static async Task Main(string[] args)
    {
        // Настройки поиска
        string searchDirectory = "C:\\Rep\\geometa"; // Текущая директория
        string targetString = "NET8.0"; // Искомая строка
        string filePattern = "*.csproj"; // Шаблон файлов
        
        Console.WriteLine($"Поиск {filePattern} файлов без строки '{targetString}'");
        Console.WriteLine($"В директории: {searchDirectory}");
        Console.WriteLine(new string('-', 50));

        try
        {
            var filesWithoutTarget = await FindCsprojFilesWithoutStringAsync(searchDirectory, filePattern, targetString);
            
            if (filesWithoutTarget.Any())
            {
                Console.WriteLine($"Найдено {filesWithoutTarget.Count} файлов без '{targetString}':");
                foreach (var file in filesWithoutTarget)
                {
                    Console.WriteLine($"  - {file}");
                }
            }
            else
            {
                Console.WriteLine($"Все .csproj файлы содержат строку '{targetString}'");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }
        
        Console.WriteLine("\nНажмите любую клавишу для выхода...");
        Console.ReadKey();
    }

    static async Task<List<string>> FindCsprojFilesWithoutStringAsync(string directory, string filePattern, string targetString)
    {
        var result = new List<string>();
        
        // Рекурсивный поиск всех .csproj файлов
        var csprojFiles = Directory.GetFiles(directory, filePattern, SearchOption.AllDirectories);
        
        Console.WriteLine($"Найдено {csprojFiles.Length} .csproj файлов. Проверка...");

        // Параллельная проверка файлов
        var tasks = csprojFiles.Select(async file =>
        {
            try
            {
                string content = await File.ReadAllTextAsync(file);
                if (!content.Contains(targetString, StringComparison.OrdinalIgnoreCase))
                {
                    return file;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка чтения файла {file}: {ex.Message}");
            }
            return null;
        });

        var results = await Task.WhenAll(tasks);
        result.AddRange(results.Where(r => r != null));
        
        return result;
    }
}*/