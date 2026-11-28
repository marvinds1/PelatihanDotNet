using System.Text;

namespace Utilities
{
    public static class Helpers
    {
        public static int GetChoice(List<string> options)
        {
            Console.WriteLine();
            for (int i = 0; i < options.Count; i++)
                Console.WriteLine($"{i + 1}. {options[i]}");
            Console.WriteLine();
            Console.WriteLine("Pick an option:");

            return int.TryParse(Console.ReadLine(), out var choice) && choice >= 1 && choice <= options.Count
                ? choice
                : -1;
        }

        public static string ReadSecret(string prompt)
        {
            Console.WriteLine(prompt);
            if (Console.IsInputRedirected)
                return Console.ReadLine() ?? string.Empty;

            var buffer = new StringBuilder();
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter) break;
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (buffer.Length > 0) buffer.Length--;
                    continue;
                }
                if (!char.IsControl(key.KeyChar)) buffer.Append(key.KeyChar);
            }
            Console.WriteLine();
            return buffer.ToString();
        }
    }
}
