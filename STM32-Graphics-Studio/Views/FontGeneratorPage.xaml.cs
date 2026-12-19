
using System.Text;
using System.Text.RegularExpressions;

#if WINDOWS
using Microsoft.UI.Xaml;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;
#endif

namespace STM32_Graphics_Studio.Views;

public partial class FontGeneratorPage : ContentView
{
    private const int MatrixSize = 7;
    private const int PixelSize = 30;

    private readonly List<char> characters = new();

    private readonly Dictionary<char, HashSet<(int Row, int Column)>> glyphs = new();

    private int currentIndex = 0;

    private HashSet<(int Row, int Column)> copiedGlyph = new();
    private bool hasCopiedGlyph = false;
    public FontGeneratorPage()
    {
        InitializeComponent();

        CreateCharacterList();

        foreach (char character in characters)
            glyphs[character] = new HashSet<(int, int)>();

        CreatePixelGrid();
        UpdateScreen();
    }

    // --------------------------------------------------
    // СПИСОК СИМВОЛОВ
    // --------------------------------------------------

    private void CreateCharacterList()
    {
        for (int i = 32; i <= 126; i++)
            characters.Add((char)i);

        const string russian =
            "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ" +
            "абвгдеёжзийклмнопрстуфхцчшщъыьэюя";

        characters.AddRange(russian);
    }

    private char CurrentCharacter => characters[currentIndex];

    // --------------------------------------------------
    // СОЗДАНИЕ МАТРИЦЫ
    // --------------------------------------------------

    private void CreatePixelGrid()
    {
        PixelGrid.RowDefinitions.Clear();
        PixelGrid.ColumnDefinitions.Clear();
        PixelGrid.Children.Clear();

        for (int i = 0; i < MatrixSize; i++)
        {
            PixelGrid.RowDefinitions.Add(
                new RowDefinition { Height = PixelSize });

            PixelGrid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = PixelSize });
        }

        for (int row = 0; row < MatrixSize; row++)
        {
            for (int column = 0; column < MatrixSize; column++)
            {
                int r = row;
                int c = column;

                var pixel = new Button
                {
                    Text = "",
                    WidthRequest = PixelSize,
                    HeightRequest = PixelSize,
                    Padding = 0,
                    Margin = 0,
                    CornerRadius = 2,
                    BackgroundColor = Colors.White,
                    BorderColor = Colors.Gray,
                    BorderWidth = 1
                };

                pixel.Clicked += (_, _) => TogglePixel(r, c);

                PixelGrid.Add(pixel, column, row);
            }
        }
    }

    // --------------------------------------------------
    // РЕДАКТИРОВАНИЕ ПИКСЕЛЕЙ
    // --------------------------------------------------

    private void TogglePixel(int row, int column)
    {
        var pixels = glyphs[CurrentCharacter];
        var position = (row, column);

        if (pixels.Contains(position))
            pixels.Remove(position);
        else
            pixels.Add(position);

        UpdatePixelGrid();
    }

    private void UpdatePixelGrid()
    {
        var pixels = glyphs[CurrentCharacter];

        foreach (var child in PixelGrid.Children)
        {
            if (child is not Button button)
                continue;

            int row = Grid.GetRow(button);
            int column = Grid.GetColumn(button);

            button.BackgroundColor =
                pixels.Contains((row, column))
                    ? Colors.Black
                    : Colors.White;
        }
    }

    // --------------------------------------------------
    // ОБНОВЛЕНИЕ ЭКРАНА
    // --------------------------------------------------

    private void UpdateScreen()
    {
        char character = CurrentCharacter;

        CurrentCharacterLabel.Text =
            character == ' ' ? "ПРОБЕЛ" : character.ToString();

        CharacterCounterLabel.Text =
            $"Символ {currentIndex + 1} из {characters.Count}";

        UpdatePixelGrid();
    }

    // --------------------------------------------------
    // ПЕРЕКЛЮЧЕНИЕ СИМВОЛОВ
    // --------------------------------------------------

    private void OnPreviousClicked(object sender, EventArgs e)
    {
        if (currentIndex > 0)
            currentIndex--;

        UpdateScreen();
    }

    private void OnNextClicked(object sender, EventArgs e)
    {
        if (currentIndex < characters.Count - 1)
            currentIndex++;

        UpdateScreen();
    }

    // --------------------------------------------------
    // ПОИСК СИМВОЛА
    // --------------------------------------------------

    private async void OnSearchClicked(object sender, EventArgs e)
    {
        string search = SearchEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(search))
            return;

        if (search.Equals(
            "ПРОБЕЛ",
            StringComparison.OrdinalIgnoreCase))
        {
            search = " ";
        }

        if (search.Length != 1)
        {
            await ShowMessage(
                "Поиск",
                "Введите один символ или слово ПРОБЕЛ.");

            return;
        }

        char requestedCharacter = search[0];

        // Сначала ищем точное совпадение.
        int index = characters.IndexOf(requestedCharacter);

        // Если введена строчная буква, пробуем заглавную.
        if (index < 0)
        {
            char upperCharacter =
                char.ToUpperInvariant(requestedCharacter);

            index = characters.IndexOf(upperCharacter);
        }

        if (index < 0)
        {
            await ShowMessage(
                "Поиск",
                "Такой символ не найден.");

            return;
        }

        currentIndex = index;

        UpdateScreen();
    }

    // --------------------------------------------------
    // СМЕЩЕНИЕ СИМВОЛА
    // --------------------------------------------------

    private void OnMoveUpClicked(object sender, EventArgs e)
    {
        MoveGlyph(-1, 0);
    }

    private void OnMoveDownClicked(object sender, EventArgs e)
    {
        MoveGlyph(1, 0);
    }

    private void OnMoveLeftClicked(object sender, EventArgs e)
    {
        MoveGlyph(0, -1);
    }

    private void OnMoveRightClicked(object sender, EventArgs e)
    {
        MoveGlyph(0, 1);
    }

    private void MoveGlyph(int rowOffset, int columnOffset)
    {
        var oldPixels = glyphs[CurrentCharacter].ToList();

        var newPixels = new HashSet<(int Row, int Column)>();

        foreach (var pixel in oldPixels)
        {
            int newRow = pixel.Row + rowOffset;
            int newColumn = pixel.Column + columnOffset;

            if (newRow >= 0 &&
                newRow < MatrixSize &&
                newColumn >= 0 &&
                newColumn < MatrixSize)
            {
                newPixels.Add((newRow, newColumn));
            }
        }

        glyphs[CurrentCharacter] = newPixels;

        UpdateScreen();
    }

    // --------------------------------------------------
    // ОЧИСТКА СИМВОЛА
    // --------------------------------------------------

    private void OnClearClicked(object sender, EventArgs e)
    {
        glyphs[CurrentCharacter].Clear();

        UpdateScreen();
    }

    // --------------------------------------------------
    // ЭКСПОРТ В HEADER
    // --------------------------------------------------


    private async void OnSaveFileClicked(object sender, EventArgs e)
    {
        try
        {
            string header = GenerateHeader();

#if WINDOWS
        var mauiWindow = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault();

        if (mauiWindow?.Handler?.PlatformView is not Microsoft.UI.Xaml.Window nativeWindow)
        {
            await ShowMessage("Ошибка", "Не удалось получить окно приложения.");
            return;
        }

        var picker = new FileSavePicker();

        IntPtr windowHandle = WindowNative.GetWindowHandle(nativeWindow);
        InitializeWithWindow.Initialize(picker, windowHandle);

        picker.SuggestedStartLocation =
            PickerLocationId.DocumentsLibrary;

        picker.SuggestedFileName = "Font7x7_Data";

        picker.FileTypeChoices.Add(
            "Header file",
            new List<string> { ".h" });

        StorageFile file = await picker.PickSaveFileAsync();

        if (file == null)
            return;

        await FileIO.WriteTextAsync(file, header);

        await ShowMessage(
            "Сохранение",
            "Файл успешно сохранён:\n" + file.Path);
#else
            await ShowMessage(
                "Недоступно",
                "Сохранение через проводник настроено для Windows.");
#endif
        }
        catch (Exception ex)
        {
            await ShowMessage("Ошибка сохранения", ex.Message);
        }
    }



    private string GenerateHeader()
    {
        var result = new StringBuilder();

        result.AppendLine("#ifndef FONT_7X7_DATA_H");
        result.AppendLine("#define FONT_7X7_DATA_H");
        result.AppendLine();
        result.AppendLine("#include <stdint.h>");
        result.AppendLine();

        result.AppendLine("const uint8_t Font7x7_Data[] = {");

        foreach (char character in characters)
        {
            result.Append("    ");

            for (int column = 0; column < MatrixSize; column++)
            {
                byte value = 0;

                for (int row = 0; row < MatrixSize; row++)
                {
                    if (glyphs[character].Contains((row, column)))
                        value |= (byte)(1 << row);
                }

                result.Append($"0x{value:X2}");

                if (column < MatrixSize - 1)
                    result.Append(", ");
            }

            string name = character == ' '
                ? "ПРОБЕЛ"
                : character.ToString();

            result.AppendLine($", // {name}");
        }

        result.AppendLine("};");
        result.AppendLine();
        result.AppendLine("#endif");

        return result.ToString();
    }


    // --------------------------------------------------
    // ИМПОРТ ИЗ HEADER
    // --------------------------------------------------


    private async void OnLoadFileClicked(object sender, EventArgs e)
    {
        try
        {
            var file = await FilePicker.Default.PickAsync();

            if (file == null)
                return;

            using Stream stream = await file.OpenReadAsync();
            using var reader = new StreamReader(stream);

            string content = await reader.ReadToEndAsync();

            // Ищем одномерный массив Font7x7_Data[].
            Match arrayMatch = Regex.Match(
                content,
                @"Font7x7_Data\s*\[[^\]]*\]\s*=\s*\{([\s\S]*?)\}\s*;",
                RegexOptions.IgnoreCase);

            if (!arrayMatch.Success)
            {
                await ShowMessage(
                    "Ошибка загрузки",
                    "Не найден массив Font7x7_Data[].");

                return;
            }

            string arrayContent = arrayMatch.Groups[1].Value;

            // Удаляем комментарии.
            arrayContent = Regex.Replace(
                arrayContent,
                @"//.*",
                "");

            arrayContent = Regex.Replace(
                arrayContent,
                @"/\*[\s\S]*?\*/",
                "");

            // Извлекаем шестнадцатеричные значения.
            MatchCollection matches = Regex.Matches(
                arrayContent,
                @"0x([0-9A-Fa-f]{1,2})");

            int requiredBytes = characters.Count * MatrixSize;

            if (matches.Count != requiredBytes)
            {
                await ShowMessage(
                    "Ошибка загрузки",
                    $"Найдено байт: {matches.Count}\n" +
                    $"Ожидалось: {requiredBytes}\n\n" +
                    "Проверь количество символов в файле.");

                return;
            }

            int byteIndex = 0;

            foreach (char character in characters)
            {
                var pixels = new HashSet<(int Row, int Column)>();

                // Каждый символ содержит 7 байт.
                for (int column = 0; column < MatrixSize; column++)
                {
                    byte value = Convert.ToByte(
                        matches[byteIndex++].Groups[1].Value,
                        16);

                    // Каждый бит соответствует строке матрицы.
                    for (int row = 0; row < MatrixSize; row++)
                    {
                        if ((value & (1 << row)) != 0)
                        {
                            pixels.Add((row, column));
                        }
                    }
                }

                glyphs[character] = pixels;
            }

            UpdateScreen();

            await ShowMessage(
                "Загрузка",
                "Шрифт успешно загружен!");
        }
        catch (Exception ex)
        {
            await ShowMessage(
                "Ошибка загрузки",
                ex.Message);
        }
    }


    // --------------------------------------------------
    // СООБЩЕНИЯ
    // --------------------------------------------------

    private async Task ShowMessage(string title, string message)
    {
        var page = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page;

        if (page != null)
            await page.DisplayAlert(title, message, "OK");
    }

    // --------------------------------------------------
    // КНОПКИ КОПИРОВАНИЯ И ВСТАВКИ
    // --------------------------------------------------


    private async void OnCopyGlyphClicked(object sender, EventArgs e)
    {
        copiedGlyph = new HashSet<(int Row, int Column)>(
            glyphs[CurrentCharacter]);

        hasCopiedGlyph = true;

        await ShowMessage(
            "Копирование",
            "Символ успешно скопирован в буфер!");
    }

    private async void OnPasteGlyphClicked(object sender, EventArgs e)
    {
        if (!hasCopiedGlyph)
        {
            await ShowMessage(
                "Вставка",
                "Буфер пуст. Сначала скопируйте какой-нибудь символ.");

            return;
        }

        glyphs[CurrentCharacter] =
            new HashSet<(int Row, int Column)>(copiedGlyph);

        UpdateScreen();

        await ShowMessage(
            "Вставка",
            "Символ успешно вставлен из буфера!");
    }


}
