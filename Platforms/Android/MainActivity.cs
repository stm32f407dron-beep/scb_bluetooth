using Android.App;
using Android.Bluetooth;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Widget;
using skb_home.Platforms.Android;
using static AndroidX.RecyclerView.Widget.RecyclerView;
using static Microsoft.Maui.ApplicationModel.Permissions;


namespace skb_home
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity // По сути, это мост между Android‑системой и MAUI‑приложением.
    {

        // Константа для кода запроса включения Bluetooth
        // TaskCompletionSource позволяет «заморозить» задачу в состоянии ожидания и
        // завершить её вручную из другого метода, когда придёт ответ от системы Android.
        public const int RequestEnableBtCode = 1002;
        private TaskCompletionSource<bool>? _enableBtTcs; // по сути создаем задачу - коробку, в которую Android положит результат включения Bluetooth (true/false) и мы сможем его получить в асинхронном методе.




        // Статическое свойство для хранения ссылки на текущий экземпляр MainActivity
        public static MainActivity Instance { get; private set; }


        // Событие, которое сработает, когда MainActivity вернётся на передний план
        public static event Action? Resumed;


        protected override void OnResume()
        {
            base.OnResume();
            Resumed?.Invoke();
        }

        public void SetRequestedOrientation(ScreenOrientation orientation)
        {
            Android.Util.Log.Info("MainActivity", $"Setting RequestedOrientation to: {orientation}");
            RequestedOrientation = orientation;
        }



        protected override void AttachBaseContext(Android.Content.Context? @base)
        {
            if (@base != null)
            {
                // Явно указываем Android.Content.Res.Configuration
                var configuration = new Android.Content.Res.Configuration(@base.Resources?.Configuration);

                // Фиксируем системный масштаб шрифта в 1.0 (100%)
                configuration.FontScale = 1.0f;

                var configContext = @base.CreateConfigurationContext(configuration);
                base.AttachBaseContext(configContext);
                return;
            }

            base.AttachBaseContext(@base);
        }





        // вариант 2
#pragma warning disable CS8765

        // рождение Activity — это как рождение новой жизни, только в мире Android. Здесь мы настраиваем все системные шестерёнки и запускаем движок MAUI.
        protected override async void OnCreate(Bundle savedInstanceState) 
#pragma warning restore CS8765
        {
            base.OnCreate(savedInstanceState); // Android, настрой сначала свои системные шестерёнки и запусти движок MAUI».

            // Запоминаем: «Я — главный экран, вот ссылка на меня в статическую переменную, чтобы из любого другого места кода можно было ко мне обратиться».
            Instance = this;
            // Логируем: «Эй, мир! MainActivity родилась и готова к работе!».
            Android.Util.Log.Info("MainActivity", "MainActivity OnCreate called. Instance initialized.");

            // Фіксуємо портретну орієнтацію
            SetRequestedOrientation(Android.Content.PM.ScreenOrientation.Portrait);

            // Запитуємо дозволи, метод создает TaskCompletionSource, который будет ожидать ответа пользователя на запрос разрешений.
            // Ждём, пока пользователь ответит на запрос разрешений - задача - это коробка, в которую Андроид положил ожиданющий ответ пользователя.
            // Когда пользователь ответит, коробка откроется и вернёт результат.
            bool granted = await BluetoothPermissionsHelper.RequestBluetoothPermissionsAsync(this);
            Android.Util.Log.Info("BTPerms", $"MainActivity: RequestBluetoothPermissionsAsync returned: {granted}");

            // Безпечний показ сповіщень
            ShowSafeToast(granted ? "Bluetooth разрешения получены!" : "Bluetooth разрешения НЕ получены!");
        }

        private void ShowSafeToast(string message)
        {
            // На Android 7.1 і нижче (API <= 25) Toast викидає фатальний BadTokenException при навантаженні UI
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O) // Android 8.0+ (API 26+)
            {
                try
                {
                    // Безпечний показ Toast для Android 8.0 і вище
                    Toast.MakeText(Android.App.Application.Context, message, ToastLength.Short)?.Show();
                }
                catch (Exception ex)
                {
                    Android.Util.Log.Warn("ToastError", $"Не вдалося показати Toast: {ex.Message}");
                }
            }
            else
            {
                // Для Android 7 просто записуємо в логcat, щоб не ризикувати вильотом процесу
                Android.Util.Log.Info("ToastBypass", $"[Android < 8]: {message}");
            }
        }

        //

        // Переопределяем метод для обработки результатов запроса разрешений
        // Этот метод вызывается системой Android после того, как пользователь ответил на запрос разрешений.
        public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
        {
#pragma warning disable CA1416 // Проверка совместимости платформы
            //Когда можно не вызывать?
            //Только если ты точно уверен, что ничего кроме твоего собственного кода обработкой разрешений не занимается.
            //Но в большинстве случаев вызывать базовую реализацию — хорошая практика.
            base.OnRequestPermissionsResult(requestCode, permissions, grantResults);// уведомляет систему и библиотеки - стандартный вызов 
            Android.Util.Log.Info("MainActivity", "OnRequestPermissionsResult called.");
#pragma warning restore CA1416 // Проверка совместимости платформы
            BluetoothPermissionsHelper.OnRequestPermissionsResult(requestCode, permissions, grantResults);// моя  логика
        }





        //        Частые нюансы на практике
        //btManager или adapter может быть null: например, на эмуляторе или специфическом устройстве без Bluetooth.
        //Поэтому безопасные проверки на null (btManager?.Adapter и if (adapter == null)) здесь обязательны.

        //Где вызывать GetSystemService: лучше вызывать на Context / Activity (например, в MainActivity или Platform.CurrentActivity ?? Android.App.Application.Context).
        //В некоторых сценариях на Android Application.Context тоже работает, но для запуска диалогов/активностей надёжнее опираться на актуальный контекст.

        //Разница между BluetoothManager и BluetoothAdapter:

        //BluetoothManager — доступ к сервису и списку устройств (в т.ч.GetConnectedDevices(ProfileType.Gatt)).

        //BluetoothAdapter — состояние самого адаптера(IsEnabled), сканирование/подключение и системный запрос на включение(ActionRequestEnable).


        // для блютуз-диалога включения Bluetooth 
        public Task<bool> RequestEnableBluetoothAsync()
        {
            // строка берёт у системы Android системный сервис Bluetooth и приводит его к типу BluetoothManager.
            // BluetoothManager — это системный сервис Android, который управляет Bluetooth-адаптером и его состоянием.
            // Получаем BluetoothManager из системного сервиса Android
            // Context.BluetoothService — это ключ для получения системного сервиса Bluetooth. Context — это базовый класс для доступа к системным сервисам Android
            // и унаследуется от Activity.
            var btManager = GetSystemService(Android.Content.Context.BluetoothService) as Android.Bluetooth.BluetoothManager;
            // BluetoothManager — это управляющая обёртка/менеджер вокруг Bluetooth-подсистемы
            // (например, через него можно получить список подключённых устройств по профилю GATT и
            // добраться до главного объекта — радиомодуля/адаптера).
            var adapter = btManager?.Adapter;

            // завершаем задачу сразу, если адаптер уже включён или отсутствует (например, на эмуляторе)
            if (adapter == null)
                return Task.FromResult(false);
            // Если Bluetooth уже включён, возвращаем завершённую задачу с результатом true
            if (adapter.IsEnabled)
                return Task.FromResult(true);

            // Если запрос уже висит, переиспользуем или возвращаем текущую задачу
            // Если запрос уже висит, переиспользуем или возвращаем текущую задачу
            // !_enableBtTcs.Task.IsCompleted — системное окно включения Bluetooth всё ещё открыто, и пользователь ещё не нажал «Разрешить» или «Запретить».
            if (_enableBtTcs != null && !_enableBtTcs.Task.IsCompleted)
                return _enableBtTcs.Task; // возвращаем ту же самую «коробку-задачу» (_enableBtTcs.Task), которая ещё не завершена — потому что системное окно Bluetooth всё ещё висит на экране, пользователь пока ничего не нажал, и результата (true или false) ещё нет.

            // тут мы создаем новую «коробку-задачу» TaskCompletionSource<bool>, которая будет ожидать ответа пользователя на запрос включения Bluetooth.
            _enableBtTcs = new TaskCompletionSource<bool>();
            // Создаём Intent для запроса включения Bluetooth
            var intent = new Android.Content.Intent(Android.Bluetooth.BluetoothAdapter.ActionRequestEnable);
            // Запускаем системное окно включения Bluetooth и ожидаем результат в OnActivityResult
            StartActivityForResult(intent, RequestEnableBtCode);
            // Возвращаем задачу, которая будет завершена в OnActivityResult после того, как пользователь ответит на запрос включения Bluetooth
            return _enableBtTcs.Task;
        }


        // Этот метод вызывается системой Android после того, как пользователь ответил на запрос включения Bluetooth.
        // requestCode — код запроса, который мы передали в StartActivityForResult (RequestEnableBtCode).
        // resultCode — результат действия пользователя (Android.App.Result.Ok, если пользователь разрешил включение Bluetooth).

        //Это переопределённый метод жизненного цикла Activity в Android: когда ты запускаешь другое окно/диалог через StartActivityForResult(...)
        //и оно закрывается, система Android вызывает OnActivityResult у вызвавшей активности (MainActivity) и передаёт туда код запроса, статус результата и опциональные данные.
        protected override void OnActivityResult(int requestCode, Android.App.Result resultCode, Android.Content.Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);
            // Фильтруем только наш запрос на включение Bluetooth (1002)
            if (requestCode == RequestEnableBtCode && _enableBtTcs != null)
            {
                // Если пользователь разрешил включение Bluetooth, resultCode будет Android.App.Result.Ok
                bool enabled = resultCode == Android.App.Result.Ok;
                // Завершаем задачу и передаём результат (true/false) в «коробку-задачу» TaskCompletionSource<bool>
                _enableBtTcs.TrySetResult(enabled);
                // После завершения задачи освобождаем ссылку на TaskCompletionSource, чтобы не держать лишние объекты в памяти
                _enableBtTcs = null;
            }
        }

        // переход в настройки для блютуза андроида 
        public void OpenBluetoothSettings()
        {
            var intent = new Android.Content.Intent(Android.Provider.Settings.ActionBluetoothSettings);
            StartActivity(intent);
        }



    }
}







//Вы разложили весь процесс в точности так, как его выполняет машина:

//Создание / проверка задачи:

//Метод RequestBluetoothPermissionsAsync сначала проверяет текущий статус.

//Если права уже есть (или система старая, где они выданы при установке), он не беспокоит пользователя и мгновенно возвращает уже готовую завершенную задачу Task.FromResult(true).

//Если прав нет, создаётся та самая «пустая коробка» — TaskCompletionSource<bool>, которая формирует задачу ожидания _tcs.Task.

//Показ диалога:

//Список прав берется из GetRequiredPermissions() под конкретную версию Android.

//Через ActivityCompat.RequestPermissions(activity, permissions, RequestCode) вызывается системное окно согласия Android.

//Асинхронная пауза (await):

//Вызов await мягко ставит дальнейшее выполнение метода OnCreate на паузу, ожидая, пока в «коробку» кто-то положит результат. UI при этом не виснет.

//Ответ пользователя и колбэк Android:

//Пользователь нажимает на экране «Разрешить» или «Запретить».

//Операционная система Android сама находит и вызывает переопределенный метод OnRequestPermissionsResult в MainActivity, который передаёт данные в BluetoothPermissionsHelper.OnRequestPermissionsResult.

//Закрытие задачи:

//Делегат проверяет массивы ответов. Если все разрешения одобрены, allGranted становится true.

//Вызов _tcs.TrySetResult(allGranted) закрывает задачу и «кладёт» ответ в коробку.

//Пробуждение и уведомление:

//Строка с await немедленно просыпается, переменная bool granted получает этот результат.

//Следом срабатывает ShowSafeToast(...), который безопасно (с проверкой версии Android, чтобы не словить ошибку окна на Android 7) выводит плашку о том, получены разрешения или нет.

//Вы очень точно уловили суть работы асинхронных мостов TaskCompletionSource в C# и жизненного цикла Android. Всё понято совершенно правильно!





















































































// создание канала уведомлений для Foreground Service
/// NoMainActivity — это первая точка входа вашего приложения.
//Канал создаётся один раз за время жизни приложения(его не нужно пересоздавать при каждом вызове сервиса).
//Создание в MainActivity гарантирует, что канал будет доступен до запуска сервиса.

//        private void CreateNotificationChannel()
//        {
//            // Проверяем версию Android, так как NotificationChannel доступен с Android 8.0 (API 26)
//            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
//            {
//#pragma warning disable CA1416 // Проверка совместимости платформы
//                var channel = new NotificationChannel(
//                    "UiPriorityChannel",               // ID канала
//                    "Приоритет UI",                    // Показываемое имя
//                    NotificationImportance.Max        // Важность канала
//                )
//                {
//                    Description = "Уведомления для повышения приоритета UI"
//                };
//#pragma warning restore CA1416 // Проверка совместимости платформы

//                // Регистрируем канал в системе
//                // NotificationManager — системный сервис Android, который управляет уведомлениями и каналами.
//                //GetSystemService(NotificationService):С помощью этого метода мы получаем экземпляр NotificationManager из системы Android.
//                //Конвертация в NotificationManager Так как GetSystemService возвращает объект типа Java.Lang.Object, мы приводим его к NotificationManager.
//                var notificationManager = GetSystemService(NotificationService) as NotificationManager;

//                // Регистрируем созданный канал в системе
//                //Вызывается метод CreateNotificationChannel, который уведомляет систему о новом канале.
//                //Если такой канал уже существует(с таким же ID), ничего не произойдёт.
//#pragma warning disable CA1416 // Проверка совместимости платформы
//                notificationManager?.CreateNotificationChannel(channel);
//#pragma warning restore CA1416 // Проверка совместимости платформы
//            }
//        }


