
using Microsoft.Maui.Controls;
using STM32_Graphics_Studio.Views;

namespace STM32_Graphics_Studio;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();

        ShowWelcomeScreen();
    }

    private void ShowWelcomeScreen()
    {
        PageTitle.Text = "Добро пожаловать";

        PageContainer.Content = new Grid
        {
            BackgroundColor = Color.FromArgb("#F0F0F0"),
            Padding = new Thickness(30),
            Children =
            {
                new VerticalStackLayout
                {
                    Spacing = 18,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Children =
                    {
                        new Label
                        {
                            Text = "STM32 Graphics Studio",
                            FontSize = 30,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#222222"),
                            HorizontalTextAlignment = TextAlignment.Center
                        },

                        new Label
                        {
                            Text = "Добро пожаловать!",
                            FontSize = 23,
                            TextColor = Color.FromArgb("#444444"),
                            HorizontalTextAlignment = TextAlignment.Center
                        },

                        new Label
                        {
                            Text =
                                "Программа предназначена для создания " +
                                "и редактирования графических данных " +
                                "для микроконтроллеров STM32.",
                            FontSize = 16,
                            TextColor = Color.FromArgb("#555555"),
                            HorizontalTextAlignment = TextAlignment.Center,
                            MaximumWidthRequest = 600
                        },

                        new Label
                        {
                            Text =
                                "Генератор шрифтов — создание и редактирование " +
                                "символов в матрице 7×7, импорт и экспорт файлов .h.\n\n" +
                                "Bitmap Editor — работа с растровыми изображениями.",
                            FontSize = 15,
                            TextColor = Color.FromArgb("#555555"),
                            HorizontalTextAlignment = TextAlignment.Center,
                            MaximumWidthRequest = 600
                        },

                        new Label
                        {
                            Text = "Выберите режим работы в боковом меню.",
                            FontSize = 17,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#333333"),
                            HorizontalTextAlignment = TextAlignment.Center
                        }
                    }
                }
            }
        };
    }

    private void OnMenuClicked(object sender, EventArgs e)
    {
        SideMenu.IsVisible = !SideMenu.IsVisible;
    }

    private void OnFontGeneratorClicked(object sender, EventArgs e)
    {
        PageTitle.Text = "Генератор шрифтов";
        PageContainer.Content = new FontGeneratorPage();
        SideMenu.IsVisible = false;
    }

    private void OnBitmapEditorClicked(object sender, EventArgs e)
    {
        PageTitle.Text = "Bitmap Editor";
        PageContainer.Content = new BitmapEditorPage();
        SideMenu.IsVisible = false;
    }
}
