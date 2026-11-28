using NUnit.Framework;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Support.UI;

namespace Lab3
{
    public class TheInternetTests
    {
        private const string BaseUrl = "https://the-internet.herokuapp.com";

        private IWebDriver _driver = null!;
        private WebDriverWait _wait = null!;
        private string _downloadDir = null!;

        [SetUp]
        public void Setup()
        {
            _downloadDir = Path.Combine(Path.GetTempPath(), "SeleniumLab3_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_downloadDir);

            //var options = new EdgeOptions();
            //options.AddUserProfilePreference("download.default_directory", _downloadDir);
            //options.AddUserProfilePreference("download.prompt_for_download", false);
            //options.AddUserProfilePreference("download.directory_upgrade", true);
            //options.AddUserProfilePreference("safebrowsing.enabled", true);
            //options.AddUserProfilePreference("plugins.always_open_pdf_externally", true);
            //_driver = new EdgeDriver(options);

            var options = new ChromeOptions();
            options.AddUserProfilePreference("download.default_directory", _downloadDir);
            options.AddUserProfilePreference("download.prompt_for_download", false);
            options.AddUserProfilePreference("download.directory_upgrade", true);
            options.AddUserProfilePreference("safebrowsing.enabled", true);
            options.AddUserProfilePreference("plugins.always_open_pdf_externally", true);
            _driver = new ChromeDriver(options);

            _driver.Manage().Window.Maximize();
            _wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(15));
            _wait.IgnoreExceptionTypes(
                typeof(NoSuchElementException),
                typeof(StaleElementReferenceException),
                typeof(ElementNotInteractableException));
        }

        private IAlert WaitForAlert(int timeoutSeconds = 5)
        {
            var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(timeoutSeconds));
            return wait.Until(d =>
            {
                try
                {
                    return d.SwitchTo().Alert();
                }
                catch (NoAlertPresentException)
                {
                    return null!;
                }
            });
        }

        /// <summary>
        /// Заповнення поля email та відправка форми відновлення пароля
        /// </summary>
        [Test]
        public void Test1_ForgotPassword()
        {
            _driver.Navigate().GoToUrl($"{BaseUrl}/forgot_password");

            var heading = _driver.FindElement(By.TagName("h2"));
            var emailInput = _driver.FindElement(By.Id("email"));
            var submitButton = _driver.FindElement(By.Id("form_submit"));

            Assert.That(heading.Text, Is.EqualTo("Forgot Password"));
            Assert.That(emailInput.Displayed && submitButton.Displayed, Is.True);

            emailInput.Clear();
            emailInput.SendKeys("student.test@example.com");
            Assert.That(emailInput.GetAttribute("value"), Is.EqualTo("student.test@example.com"));

            submitButton.Click();

            // Демо-сайт повертає або підтвердження, або Internal Server Error (поштовий клієнт вимкнено)
            _wait.Until(d => d.FindElements(By.Id("email")).Count == 0);
            string bodyText = _driver.FindElement(By.TagName("body")).Text;
            Assert.That(
                bodyText.Contains("Your e-mail's been sent!") || bodyText.Contains("Internal Server Error"),
                Is.True,
                $"Неочікувана відповідь сторінки: {bodyText}");
        }

        /// <summary>
        /// Переміщення повзунка та перевірка зміни значення
        /// </summary>
        [Test]
        public void Test2_HorizontalSlider()
        {
            _driver.Navigate().GoToUrl($"{BaseUrl}/horizontal_slider");

            var slider = _driver.FindElement(By.CssSelector(".sliderContainer input[type='range']"));
            var rangeText = _driver.FindElement(By.Id("range"));

            Assert.That(rangeText.Text, Is.EqualTo("0"));

            for (int i = 0; i < 5; i++)
            {
                slider.SendKeys(Keys.ArrowRight);
            }

            Assert.That(rangeText.Text, Is.EqualTo("2.5"));
        }

        /// <summary>
        /// Вибір опції зі спадного списку за допомогою SelectElement
        /// </summary>
        [Test]
        public void Test3_Dropdown()
        {
            _driver.Navigate().GoToUrl($"{BaseUrl}/dropdown");

            var select = new SelectElement(_driver.FindElement(By.Id("dropdown")));
            select.SelectByText("Option 2");

            Assert.That(select.SelectedOption.Text, Is.EqualTo("Option 2"));
            Assert.That(select.SelectedOption.GetAttribute("value"), Is.EqualTo("2"));
        }

        /// <summary>
        /// Перевірка заголовка та валідація тексту з урахуванням випадкової одруківки
        /// </summary>
        [Test]
        public void Test4_Typos()
        {
            _driver.Navigate().GoToUrl($"{BaseUrl}/typos");

            var heading = _driver.FindElement(By.TagName("h3"));
            var paragraphs = _driver.FindElements(By.CssSelector(".example p"));

            Assert.That(heading.Text, Is.EqualTo("Typos"));
            Assert.That(paragraphs.Count, Is.EqualTo(2));

            string text = paragraphs[1].Text;
            bool isExpectedVariant =
                text == "Sometimes you'll see a typo, other times you won't." ||
                text == "Sometimes you'll see a typo, other times you won,t.";

            Assert.That(isExpectedVariant, Is.True, $"Неочікуваний текст абзацу: {text}");
        }

        /// <summary>
        /// Очікування модального вікна, перевірка заголовка та закриття
        /// </summary>
        [Test]
        public void Test5_EntryAd()
        {
            _driver.Navigate().GoToUrl($"{BaseUrl}/entry_ad");

            _wait.Until(d => d.FindElement(By.Id("modal")).Displayed);
            var modalTitle = _driver.FindElement(By.CssSelector("#modal .modal-title h3"));
            Assert.That(modalTitle.Text.Trim().ToUpperInvariant(), Is.EqualTo("THIS IS A MODAL WINDOW"));

            var closeButton = _wait.Until(d =>
            {
                var btn = d.FindElement(By.CssSelector("#modal .modal-footer p"));
                return btn.Displayed && btn.Enabled ? btn : null!;
            });
            closeButton.Click();

            bool isHidden = _wait.Until(d => !d.FindElement(By.Id("modal")).Displayed);
            Assert.That(isHidden, Is.True);
        }

        /// <summary>
        /// Завантаження файлу та перевірка його появи на диску
        /// </summary>
        [Test]
        public void Test6_FileDownload()
        {
            _driver.Navigate().GoToUrl($"{BaseUrl}/download");

            var fileLinks = _driver.FindElements(By.CssSelector(".example a"));
            Assert.That(fileLinks, Is.Not.Empty);

            fileLinks[0].Click();

            string downloadedFile = _wait.Until(d =>
            {
                var files = Directory.GetFiles(_downloadDir)
                    .Where(f => !f.EndsWith(".crdownload", StringComparison.OrdinalIgnoreCase)
                             && !f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                return files.Count > 0 && new FileInfo(files[0]).Length > 0 ? files[0] : null!;
            });

            Assert.That(File.Exists(downloadedFile), Is.True);
            Assert.That(new FileInfo(downloadedFile).Length, Is.GreaterThan(0));
        }

        /// <summary>
        /// Проходження HTTP Basic-автентифікації через URL
        /// </summary>
        [Test]
        public void Test7_BasicAuth()
        {
            _driver.Navigate().GoToUrl("https://admin:admin@the-internet.herokuapp.com/basic_auth");

            var heading = _driver.FindElement(By.TagName("h3"));
            var message = _driver.FindElement(By.CssSelector(".example p"));

            Assert.That(heading.Text, Is.EqualTo("Basic Auth"));
            Assert.That(message.Text, Does.Contain("Congratulations! You must have the proper credentials."));
        }

        /// <summary>
        /// Клік по Start та явне очікування появи тексту Hello World!
        /// </summary>
        [Test]
        public void Test8_DynamicLoading()
        {
            _driver.Navigate().GoToUrl($"{BaseUrl}/dynamic_loading");
            _driver.FindElement(By.CssSelector("a[href='/dynamic_loading/2']")).Click();

            _driver.FindElement(By.CssSelector("#start button")).Click();

            string loadedText = _wait.Until(d =>
            {
                var el = d.FindElement(By.CssSelector("#finish h4"));
                return el.Displayed && !string.IsNullOrWhiteSpace(el.Text) ? el.Text : null!;
            });

            Assert.That(loadedText, Is.EqualTo("Hello World!"));
        }

        /// <summary>
        /// Правий клік по області та перевірка JavaScript-алерта
        /// </summary>
        [Test]
        public void Test9_ContextMenu()
        {
            _driver.Navigate().GoToUrl($"{BaseUrl}/context_menu");

            var hotSpot = _driver.FindElement(By.Id("hot-spot"));
            new Actions(_driver).ContextClick(hotSpot).Perform();

            IAlert alert = WaitForAlert();
            Assert.That(alert.Text, Is.EqualTo("You selected a context menu"));
            alert.Accept();
        }

        /// <summary>
        /// Перехід за редиректом на Status Codes і перевірка сторінки 200
        /// </summary>
        [Test]
        public void Test10_RedirectLink()
        {
            _driver.Navigate().GoToUrl($"{BaseUrl}/redirector");

            _driver.FindElement(By.Id("redirect")).Click();
            _wait.Until(d => d.Url.Contains("/status_codes"));

            Assert.That(_driver.Url, Does.EndWith("/status_codes"));
            Assert.That(_driver.FindElement(By.TagName("h3")).Text, Is.EqualTo("Status Codes"));

            _driver.FindElement(By.LinkText("200")).Click();
            string content = _driver.FindElement(By.CssSelector(".example p")).Text;
            Assert.That(content, Does.Contain("This page returned a 200 status code."));
        }

        [TearDown]
        public void TearDown()
        {
            _driver?.Quit();
            _driver?.Dispose();

            try
            {
                if (Directory.Exists(_downloadDir))
                    Directory.Delete(_downloadDir, true);
            }
            catch
            {
                // Ігноруємо, якщо ОС ще утримує файл
            }
        }
    }
}