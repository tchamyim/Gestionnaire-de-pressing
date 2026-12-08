using System.Windows;
using FreshCare.Core.Modele.Interfaces;

namespace FreshCare.App;

public partial class LoginWindow : Window
{
    private readonly IServiceAuthentification _authentification;

    public SessionEmploye? Session { get; private set; }

    public LoginWindow(IServiceAuthentification authentification)
    {
        _authentification = authentification ?? throw new ArgumentNullException(nameof(authentification));
        InitializeComponent();
        Loaded += (_, _) => LoginInput.Focus();
    }

    private async void Connexion_Click(object sender, RoutedEventArgs e)
    {
        ConnexionButton.IsEnabled = false;
        MessageText.Text = "Vérification du compte…";
        try
        {
            Session = await _authentification.ConnexionAsync(LoginInput.Text, PasswordInput.Password);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageText.Text = ex.Message;
            PasswordInput.Clear();
            PasswordInput.Focus();
        }
        finally
        {
            ConnexionButton.IsEnabled = true;
        }
    }
}
