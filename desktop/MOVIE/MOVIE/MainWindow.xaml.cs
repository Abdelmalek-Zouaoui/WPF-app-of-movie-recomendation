using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MoviesApp
{
    public partial class MainWindow : Window
    {
        private readonly HttpClient client;

        public MainWindow()
        {
            InitializeComponent();
            client = new HttpClient();

            this.Loaded += MainWindow_Loaded;
        }
        // -- the welcome message function
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            AddStyledBotMessage(" Welcome! Tell me which movie you want a recommendation for.");
        }

        // --- Add Styled Bot Message ---
        private void AddStyledBotMessage(string message)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(40, 40, 60)), // steel blue color
                CornerRadius = new CornerRadius(15),
                Padding = new Thickness(12),
                Margin = new Thickness(5),
                HorizontalAlignment = HorizontalAlignment.Left,
                MaxWidth = 500
            };

            var stack = new StackPanel();

            var textBlock = new TextBlock
            {
                Text = message,
                FontWeight = FontWeights.Bold,
                FontSize = 16,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap
            };

            stack.Children.Add(textBlock);
            border.Child = stack;
            ChatPanel.Children.Add(border);
            ChatScroll.ScrollToBottom();
        }

        // --- Send Button Click ---
        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            string userMessage = InputBox.Text.Trim();
            if (string.IsNullOrEmpty(userMessage))
                return;

            AddUserMessage(userMessage);
            InputBox.Text = "";

            // Get recommendations from backend
            string jsonResponse = await GetMovieRecommendations(userMessage);

            // Parse JSON and display nicely
            DisplayMovieRecommendations(jsonResponse);
        }

        // --- Add User Message ---
        private void AddUserMessage(string message)
        {
            var border = new Border
            {
                Background = Brushes.DarkBlue,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8),
                Margin = new Thickness(5),
                HorizontalAlignment = HorizontalAlignment.Right,
                MaxWidth = 400,
            };

            var textBlock = new TextBlock
            {
                Text = message,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
            };

            border.Child = textBlock;
            ChatPanel.Children.Add(border);
            ChatScroll.ScrollToBottom();
        }

        // --- Add Bot Message (simple text) ---
        private void AddBotMessage(string message)
        {
            var border = new Border
            {
                Background = Brushes.DarkGray,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8),
                Margin = new Thickness(5),
                HorizontalAlignment = HorizontalAlignment.Left,
                MaxWidth = 400,
            };

            var textBlock = new TextBlock
            {
                Text = message,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
            };

            border.Child = textBlock;
            ChatPanel.Children.Add(border);
            ChatScroll.ScrollToBottom();
        }

        // --- Display Movie Posts ---
        private void DisplayMovieRecommendations(string json)
        {
            try
            {
                var doc = JsonDocument.Parse(json);

                // Check if message key exists (error message)
                if (doc.RootElement.TryGetProperty("message", out JsonElement msg))
                {
                    AddBotMessage(msg.GetString());
                    return;
                }

                // Get recommendations array
                var recommendations = doc.RootElement.GetProperty("recommendations");

                foreach (var movie in recommendations.EnumerateArray())
                {
                    string title = movie.GetProperty("title").GetString();
                    string overview = movie.GetProperty("overview").GetString();
                    double rating = movie.GetProperty("rating").GetDouble();
                    string date = movie.GetProperty("release_date").GetString();
                    string poster = movie.TryGetProperty("poster", out var p) ? p.GetString() : null;

                    AddMoviePost(title, overview, rating, date, poster);
                }
            }
            catch (Exception ex)
            {
                AddBotMessage("Error parsing response: " + ex.Message);
            }
        }

        // --- Add Movie Post (styled) ---
        private void AddMoviePost(string title, string overview, double rating, string releaseDate, string posterUrl)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(40, 40, 60)), // dark slate
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(10),
                Margin = new Thickness(5),
                HorizontalAlignment = HorizontalAlignment.Left,
                MaxWidth = 500,
            };

            var mainStack = new StackPanel { Orientation = Orientation.Horizontal };

            // Poster Image
            if (!string.IsNullOrEmpty(posterUrl))
            {
                var poster = new Image
                {
                    Source = new BitmapImage(new Uri(posterUrl)),
                    Width = 100,
                    Height = 150,
                    Margin = new Thickness(0, 0, 10, 0),
                    Stretch = Stretch.UniformToFill
                };
                mainStack.Children.Add(poster);
            }

            // Info Stack
            var infoStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                MaxWidth = 380 // adjust to fit inside border next to poster
            };

            var titleBlock = new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.Bold,
                FontSize = 16,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap
            };

            var overviewBlock = new TextBlock
            {
                Text = overview,
                FontSize = 14,
                Foreground = Brushes.WhiteSmoke,
                TextWrapping = TextWrapping.Wrap, // allows multi-line
                TextTrimming = TextTrimming.None,  // do not clip
                Margin = new Thickness(0, 5, 0, 5)
            };

            // Stars for rating
            int starCount = (int)Math.Round(rating);
            var stars = new string('★', starCount);
            var ratingBlock = new TextBlock
            {
                Text = $"{stars} ({rating}/10) | Released: {releaseDate}",
                FontSize = 12,
                FontStyle = FontStyles.Italic,
                Foreground = Brushes.Gold,
                TextWrapping = TextWrapping.Wrap
            };

            infoStack.Children.Add(titleBlock);
            infoStack.Children.Add(overviewBlock);
            infoStack.Children.Add(ratingBlock);

            mainStack.Children.Add(infoStack);

            border.Child = mainStack;

            ChatPanel.Children.Add(border);
            ChatScroll.ScrollToBottom();
        }


        // --- Call Backend API ---
        private async Task<string> GetMovieRecommendations(string userMessage)
        {
            try
            {
                var payload = new { favorite_movies = userMessage };
                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

                var response = await client.PostAsync("http://127.0.0.1:8000/recommend", content);
                response.EnsureSuccessStatusCode();

                return await response.Content.ReadAsStringAsync();
            }
            catch (Exception ex)
            {
                return "{\"message\": \"Error: " + ex.Message + "\"}";
            }
        }
    }
}
