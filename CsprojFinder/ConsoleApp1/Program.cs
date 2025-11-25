using System;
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
}