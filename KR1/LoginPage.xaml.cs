using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data.Entity;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace KR1
{
    /// <summary>
    /// Логика взаимодействия для LoginPage.xaml
    /// </summary>
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }
        private void LoginBtn_Click(object sender, RoutedEventArgs e)
        {
            var login = LoginTBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(login))
            {
                MessageBox.Show("Укажите логин");
                return;
            }
            var Context = YakovlevShoesEntities.GetContext();
            var user = Context.Users.Include(u => u.Roles).FirstOrDefault(u => u.Login == login);
            if (user == null)
            {
                MessageBox.Show("Такого логина не найдено");
            }
            else
            {
                Application.Current.Properties["CurrentUser"] = user;
                NavigateToLogin();
            }
        }
        private void LoginGuestBtn_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Properties["CurrentUser"] = null;
            NavigateToLogin();
        }
        private void NavigateToLogin()
        {
            Manager.MainFrame.Navigate(new ShoesPage());
        }

        //private void AdminLogin_Click(object sender, RoutedEventArgs e)
        //{
        //    var AdminLogin = "apopov";
        //    LoginTBox.Text = AdminLogin;
        //}

        //private void ManagerLogin_Click(object sender, RoutedEventArgs e)
        //{
        //    var ManagerLogin = "ekuznetsova";
        //    LoginTBox.Text = ManagerLogin;
        //}

        //private void UserLogin_Click(object sender, RoutedEventArgs e)
        //{
        //    var UserLogin = "dsmirnov";
        //    LoginTBox.Text = UserLogin;
        //}
    }
}
