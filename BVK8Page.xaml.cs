
using System.Collections.ObjectModel;
using System.ComponentModel;


namespace skb_home;

public partial class BVK8Page : ContentPage
{

    // Ссылка на сервис Bluetooth, который будет использоваться для взаимодействия с Bluetooth-устройствами.
    private readonly IBluetooth_service _bluetoothService;


    // Ссылка на родительскую страницу Varta_832, которая может использоваться для навигации между страницами.
    private readonly Varta_832 _parentPage;

    // ObservableCollection для хранения текущих данных о петлях блока БВК-8. Эта к��ллекция будет использоваться для привязки данных к пользовательскому интерфейсу.
    public ObservableCollection<LoopRowModel_BVK8> CurrentBlockLoops { get; } = new ObservableCollection<LoopRowModel_BVK8>();
    // Список для хранения всех строк данных блоков БВК-8.
    private readonly List<LoopRowModel_BVK8> _allLoops = new List<LoopRowModel_BVK8>();


    //номер блока БВК-8
    private int BVK8_modul = 1;

    // создадим токен отмены
    private CancellationTokenSource? _cancellationTokenSource = new CancellationTokenSource();

    // Храним текущий выбранный сетевой адрес прибора (число от 1 до 15)
    private int _currentDeviceAddress = 1;

    //для кнопок
    private bool _isProcessing_next = false;

    private bool _isProcessing_prev = false;

    // флаг для считывания данных
    private bool _isProcessing = false;

    //переменная для перехода по блочному меню 
    private bool Page_OnStubTabClicked = false;

    public BVK8Page(IBluetooth_service bluetoothService, Varta_832 parentPage)
    {
        _bluetoothService = bluetoothService;
        _parentPage = parentPage;

        InitializeComponent();


        _bluetoothService.ReceiverData_Varta832(); // Запуск задачи по приему данных от устройства Varta 832 через Bluetooth.

        // Установка контекста привязки для страницы, чтобы элементы пользовательского интерфейса могли связываться с данными и командами, определенными в этом классе.
        BindingContext = this;

        // Инициализация глобального списка всех ключей блоков БВК-8.
        InitializeAllLoops();


        for (int i = 0; i < 8; i++)
        {
            // Добавление первых 15 элементов из глобального списка всех ключей в коллекцию CurrentBlockLoops для отображения на пользовательском интерфейсе.
            CurrentBlockLoops.Add(_allLoops[i]);
        }


        // Очистка элементов в DeviceAddressPicker, чтобы подготовить его к заполнению новыми значениями.
        DeviceAddressPicker.Items.Clear();
        // Picker заполняется в C# вручную через коллекцию Items (список строк)
        for (int i = 1; i <= 15; i++)
        {
            // Добавление чисел от 1 до 15 в DeviceAddressPicker, чтобы пользователь мог выбрать сетевой адрес прибора.
            DeviceAddressPicker.Items.Add($"{i} - ВАРТА832");
        }


        //первичный адресс
        DeviceAddressPicker.SelectedIndex = 0;
    }


    // Переопределение метода OnAppearing, который вызывается при отображении страницы
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _bluetoothService.DataReceivedFrameBVK8 -= OnDataReceivedFrameBVK8; // Отписка от события получения данных от устройства Varta 832 через Bluetooth.
        _bluetoothService.DataReceivedVarta832 -= AddTerminalText; // Отписка от события получения данных от устройства Varta 832 через Bluetooth.
        _bluetoothService.DataReceivedFrameBVK8 += OnDataReceivedFrameBVK8; // Подписка на событие получения данных от устройства Varta 832 через Bluetooth.
        _bluetoothService.DataReceivedVarta832 += AddTerminalText; // Подписка на событие получения данных от устройства Varta 832 через Bluetooth.
        Title = "ВАРТА832 модуль БVK8";
    }


    // Переопределение метода OnDisappearing, который вызывается при скрытии страницы

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _bluetoothService.DataReceivedFrameBVK8 -= OnDataReceivedFrameBVK8; // Отписка от события получения данных от устройства Varta 832 через Bluetooth.
        _bluetoothService.DataReceivedVarta832 -= AddTerminalText; // Отписка от события получения данных от устройства Varta 832 через Bluetooth.
        _cancellationTokenSource?.Cancel(); // Отмена текущей задачи, если она существует, при скрытии страницы.
     //   _cancellationTokenSource?.Dispose(); // Освобождение ресурсов CancellationTokenSource при скрытии страницы.
    }


    // выбор модуля БВК-8
    private void ShowBlock(int blockIndex) 
    { 
    
      int modulBVK8 = blockIndex;
      int startIndex = (modulBVK8 - 1) * 8;
       
        CurrentBlockLoops.Clear();

        for (int i = 0; i < 8; i++)
        {

            if (i + startIndex < _allLoops.Count) { CurrentBlockLoops.Add(_allLoops[startIndex + i]); }
          
        }


    }



    // Метод, который вызывается при получении кадра данных от устройства Varta 832 через Bluetooth.
    private void OnDataReceivedFrameBVK8(VartaFrameBVK8 frame)
    {

      // Обеспечивает выполнение кода в основном потоке пользовательского интерфейса, чтобы избежать проблем с обновлением UI из фонового потока.
        MainThread.BeginInvokeOnMainThread(delegate () {

            if (frame == null) 
            {
                _ = DisplayAlert("Debug BVK8", "frame == null", "OK");

                return;

            }
            // Проверка, что SubIndex можно преобразовать в целое число. Если нет, то метод завершает выполнение.
            if (!int.TryParse(frame.SubIndex, out int subIndex))
            {

                _ = DisplayAlert("Debug BVK8", $"SubIndex='{frame.SubIndex}', BVK8_modul={BVK8_modul}, Values={frame.Values?.Count ?? -1}", "OK");
                return;

            }



         //   _ = DisplayAlert("Debug BVK8", $"SubIndex='{frame.SubIndex}', BVK8_modul={BVK8_modul}, Values={frame.Values?.Count ?? -1}", "OK");
            if (subIndex == BVK8_modul)
            {
                //вычисляем ячейку памяти для текущего блока БВК-8 и для глобальной памяти _allLoops
                int blockstartIndex = (subIndex - 1) * 8;
                // условие выхода за пределы _allLoops
                if (blockstartIndex < 0 || blockstartIndex + 7 >= _allLoops.Count) return;
                // ложим данные по ячейкам глобальной памяти  _allLoops
                for (int i = 0; i < 8; i++)
                {
                    // создаем временную локальную переменную
                    var value = _allLoops[blockstartIndex + i];
                    //проверка есть ли такое количество
                    if (i < frame.Values.Count)
                    {
                        //сохраняем данные в глобальную память _allLoops, которы е пришли из кадра данных frame блютус
                        value.StatusText = frame.Values[i].Value;
                        value.StatusCode = frame.Values[i].Code;
                        value.Address = frame.Values[i].Address;

                    }


                }

                ShowBlock(subIndex); // Обновление отображаемого блока БВК-8 на пользовательском интерфейсе с использованием текущего значения BVK8_modul.

                // Диагностика: смотрим, сколько значений пришло в frame.Values и что записалось в первую строку блока
                //var firstRow = _allLoops[blockstartIndex];
                //_ = DisplayAlert(
                //    "BVK8 кадр",
                //    $"Модуль: {subIndex}, Values: {frame.Values.Count}\n" +
                //    $"Стан: {firstRow.StatusText ?? "null"}, Код: {firstRow.StatusCode ?? "null"}, Адреса: {firstRow.Address ?? "null"}",
                //    "OK");






            }



        }); 


    }


    //подготовка отправки команды Тх
    private string BuildCommand(int deviceAddress, int bvk8Number)
    {
        byte[] frameBytes = null;


        // 1. Внутренний фрейм по протоколу для БВШ
        frameBytes = new byte[]
       {
                0x01,                        // 1. Read (тип операции: чтение = 0x01)
                (byte)deviceAddress,         // 2. Address (сетевой адрес прибора 1..16 из Picker-а)
                0x00, 0x00, 0x30, 0x1E,      // 3. Index (запрос шлейфов БВШ)
                (byte)bvk8Number,             // 4. Subindex (номер блока БВШ: 1, 2, 3 или 4)
                0x12                         // 5. Length (длина данных)
       };


        // 2. Считаем контрольную сумму по этим байтам
        int sum = 0;
        foreach (var b in frameBytes)
        {
            sum += b;
        }
        byte checksum = (byte)(sum & 0xFF);

        // 3. Добавляем чексумму в конец массива
        byte[] fullPacket = new byte[frameBytes.Length + 1];
        Array.Copy(frameBytes, fullPacket, frameBytes.Length);
        fullPacket[fullPacket.Length - 1] = checksum;

        // 4. Переводим в ASCII-HEX строку (которая пойдёт в TransmitterData)
        return BitConverter.ToString(fullPacket).Replace("-", "");
    }








    // Считтать текущий блок БВК-8
    private async void OnReadCurrentBvk8Clicked(object sender, EventArgs e)
    {

        if (_isProcessing) return; // Проверка, что в данный момент не выполняется друга�� операция считывания. Если выполняется, то метод завершает выполнение.
        _isProcessing = true;

        try
        {

            BtnReadCurrent.IsEnabled = false; // Отключение кнопки, чтобы предотвратить повторные нажатия во время выполнения операции считывания.
            // Формирование команды для отправки на устройство Varta 832 через Bluetooth с использованием текущего сетевого адреса и номера блока БВК-8.
            string cmd = BuildCommand(_currentDeviceAddress, BVK8_modul);

            if (_bluetoothService != null)
            {
                await _bluetoothService.TransmitterData(cmd); // Асинхронная отправка команды на устройство Varta 832 через Bluetooth.
                await Task.Delay(150); // Задержка на 300 миллисекунд для ожидания ответа от устройства перед продолжением выполнения.

            }



        }
        catch (Exception ex)
        {
            await DisplayAlert("Помилка", $"Не вдалося зчитати БВК-8 {BVK8_modul}: {ex.Message}", "OK"); // Отображение сообщения об ошибке пользователю, если произошла ошибка при отправке команды.
            //throw;
        }
        finally
        {
            _isProcessing = false; // Сброс флага, указывающего на выполнение операции считывания, после завершения операции.
            BtnReadCurrent.IsEnabled = true; // Включение кнопки после завершения операции считывания, чтобы пользователь мог снова инициировать операцию.
        }








    }

    //задача отмены
    private async Task ScheduleShowBlockAsync(int bkv8) 
    { 
        _cancellationTokenSource?.Cancel(); // Отмена предыдущей задачи, если она существует.
        _cancellationTokenSource?.Dispose(); // Освобождение ресурсов предыдущего CancellationTokenSource.

        var newCancellationTokenSource = new CancellationTokenSource();// Создание нового CancellationTokenSource для новой задачи.

        _cancellationTokenSource = newCancellationTokenSource; // Присвоение нового CancellationTokenSource текущему полю.


        try
        {

            // Задержка на 1 секунду перед выполнением задачи. Если токен отмены был вызван, то будет выброшено исключение TaskCanceledException.
            await Task.Delay(650, newCancellationTokenSource.Token);
            // Выполнение метода ShowBlock в основном потоке пользовательского интерфейса, если токен отмены не был вызван.
            // Через Dispatcher текущей страницы
            Dispatcher.Dispatch(delegate()
            {
                // Проверка, что токен отмены не был вызван перед выполнением метода ShowBlock.
                if (!_cancellationTokenSource.Token.IsCancellationRequested)
                {
                    ShowBlock(bkv8);
                }
            });

        }
        catch (Exception)
        {

            
        }


    }



    // ввод значения
    private void OnRemoteEntryChanged(object sender, TextChangedEventArgs e)
    {

        if (int.TryParse(e.NewTextValue, out int value) && value >= 1 && value <= 15)
        {
            BtnReadCurrent.Text = $"Зчитати БВК-8({value})";
            BVK8_modul = value;
            _ = ScheduleShowBlockAsync(value);

        }
        else 
        {
          _= DisplayAlert("Помилка", "Введіть число від 1 до 15", "OK");
        }




    }


    // кнопки по просмотру блоков
    private void OnPrevBvk8Clicked(object sender, EventArgs e)
    {

        if (_isProcessing_prev) return;
        _isProcessing_prev = true;

        try
        {
            int bvk8 = BVK8_modul;
            bvk8--;
            if (bvk8 < 1) bvk8 = 1;
            if (bvk8 > 15) bvk8 = 15;
            BVK8_modul = bvk8;
            BtnReadCurrent.Text = $"Зчитати БВК-8({bvk8})";
            EntryRemoteBlockNumber.Text = bvk8.ToString();
        }
        catch (Exception)
        {

           
        }
        finally
        {
            _isProcessing_prev = false;
        }



    }

    private void OnNextBvk8Clicked(object sender, EventArgs e)
    {


        if (_isProcessing_next) return;
        _isProcessing_next = true;
        try
        {
            int bvk8 = BVK8_modul;
            bvk8++;
            if (bvk8 < 1) bvk8 = 1;
            if (bvk8 > 15) bvk8 = 15;
            BVK8_modul = bvk8;
            BtnReadCurrent.Text = $"Зчитати БВК-8({bvk8})";
            EntryRemoteBlockNumber.Text = bvk8.ToString();
        }
        catch (Exception)
        {

        }
        finally
        {
            _isProcessing_next = false;
        }

    }



    private async void OnClearClicked(object sender, EventArgs e)
    {

    }

    private async void OnSaveClicked(object sender, EventArgs e) { }


    private void OnDeviceAddressChanged(object sender, EventArgs e) 
    {

        if (DeviceAddressPicker.SelectedIndex >= 0) { _currentDeviceAddress = DeviceAddressPicker.SelectedIndex + 1; }
    }


    // обработчик прерывания для терминала
    public void AddTerminalText(string text)
    {
        if (TerminalSwitch?.IsToggled != true) return; //выходим если свитч терминал - false
        MainThread.BeginInvokeOnMainThread(delegate () {

            if (label4 == null || scrollView == null) return; //доп. защита, если страница еще не создана или метод вызван до иницилизации страницы
            label4.Text += $"[{DateTime.Now:HH:mm:ss}] {text}\n";
            // плавно прокручивает контейнер scrollView вниз к концу label4 (ScrollToPosition.End), чтобы свежая строка всегда была видна пользователю.
            scrollView.ScrollToAsync(label4, ScrollToPosition.End, animated: true);

        });

    }




    private async void OnTerminalToggled(object sender, ToggledEventArgs e) 
    {


        if (e.Value)
        {
            TerminalBorder.IsVisible = true;
            TerminalBorder.Opacity = 0;
            await TerminalBorder.FadeTo(1, 300);
            label4.Text = $"[{DateTime.Now:HH:mm:ss}] Термінал активовано\n";

        }
        else
        {
            await TerminalBorder.FadeTo(0, 300);
            TerminalBorder.IsVisible = false;


        }


    }

    private async void OnClearTerminalClicked(object sender, EventArgs e)
    {
        label4.Text = "";
    }

    //private async void OnStubTabClicked(object sender, EventArgs e)
    //   {

    //       if (Page_OnStubTabClicked) { return; }

    //       Page_OnStubTabClicked = true;

    //       try
    //       {

    //           if (sender is Button b)
    //           {

    //               if (b.Text == "БВШ")
    //               {
    //                   if (Navigation.NavigationStack.Count > 1) { await Navigation.PopAsync(); }

    //               }

    //               else if (b.Text == "БКН")
    //               {

    //                  await _parentPage.NavigateToBknAsync();
    //               }


    //           }





    //       }
    //       catch (Exception)
    //       {

    //           throw;
    //       }
    //       finally
    //       {
    //           Page_OnStubTabClicked = false;
    //       }



    //   }

    private async void OnStubTabClicked(object sender, EventArgs e)
    {

        if(Page_OnStubTabClicked) { return; }
        if (sender is not Button b) return;

        Page_OnStubTabClicked = true;

       
        Color? oldColor = b.BackgroundColor;

        try
        {

           

            switch (b.Text)
            {
                case "БВШ":
                    if (Navigation.NavigationStack.Count > 1)
                    {
                        b.BackgroundColor = Color.FromArgb("#777777");
                        await Task.Delay(200); // Короткая задержка для визуального эффекта
                        b.BackgroundColor = oldColor;
                      //  await Navigation.PopToRootAsync();
                        await _parentPage.ReturnToVartaAsync();

                    } 
                    break;

                case "БКН":

                    b.BackgroundColor = Color.FromArgb("#777777");
                    await Task.Delay(200); // Короткая задержка для визуального эффекта
                    b.BackgroundColor = oldColor;
                    await _parentPage.NavigateToBknAsync();
                    break;

                case "БВК-8":
                  //  await _parentPage.NavigateToBvk8Async();
                    break;



            }





        }
        catch (Exception ex)
        {

          //  throw;
        }
        finally
        {
            b.BackgroundColor = oldColor;
            Page_OnStubTabClicked = false;
        }


        
    }


    private void InitializeAllLoops()
    {
        _allLoops.Clear();
        int number = 1;

        for (int bvk8 = 1; bvk8 <= 15; bvk8++)
        {

            for (int loop = 1; loop <= 8; loop++)
            {

                _allLoops.Add(new LoopRowModel_BVK8
                {
                    Number = number.ToString(),
                    Address = $"null",
                    LoopKey = $"{loop}",
                    Identifier = $"Идентифікатор-{number}",
                    StatusText = "null",
                    StatusCode = "null"
                });

                number++;
            }


        }

    }

}

public class LoopRowModel_BVK8 : INotifyPropertyChanged
{

    private string? _number;

    private string? _address;

    private string? _loopKey;


    private string? _identifier;

    private string? _statusText;

    private string? _statusCode;


    private Color? _rowBackgroundColor;



    public string? Number 
    {
        get { return _number; }

        set
        {
            _number = value;
            OnPropertyChanged(nameof(Number));
        }


    }
  
    public string? Address {

        get { return _address; }

        set {_address = value; OnPropertyChanged(nameof(Address)); } 
    
    }

    public string? LoopKey
    {
        get { return _loopKey; }
        set { _loopKey = value; OnPropertyChanged(nameof(LoopKey)); }
    }

    public string? Identifier
    { 
        get { return _identifier; }
        set { _identifier = value; OnPropertyChanged(nameof(Identifier)); }
    }

    public string? StatusText
    { 
        get { return _statusText; }
        set
        {
            _statusText = value;
            OnPropertyChanged(nameof(StatusText));
            UpdateRowColor();
        }
    }

    public string? StatusCode 
    {
        get { return _statusCode; }
        set { _statusCode = value; OnPropertyChanged(nameof(StatusCode)); }
    }

    public Color? RowBackgroundColor
    {
        get { return _rowBackgroundColor; }
        set { _rowBackgroundColor = value; OnPropertyChanged(nameof(RowBackgroundColor)); }
    }


    //private void UpdateRowColor()
    //{

    //    if (string.IsNullOrEmpty(StatusText))
    //    {
    //        RowBackgroundColor = Color.FromArgb("#C8E6C9");
    //        return;

    //    }

    //    if (StatusText.Contains("ВИМКНЕНО", StringComparison.OrdinalIgnoreCase))
    //    {
    //        RowBackgroundColor = Color.FromArgb("#FFD54F");
    //    }
    //    else { RowBackgroundColor = Color.FromArgb("#82E0AA"); }
    //}


    private void UpdateRowColor()
    {
        if (string.IsNullOrEmpty(StatusText))
        {
            RowBackgroundColor = Color.FromArgb("#C8E6C9");
            return;
        }

        // Срабатывает и на "Вимкнено", и на "Імп. Вимкнено" (и "ВИМКНЕНО")
        if (StatusText.Contains("вимкнено", StringComparison.OrdinalIgnoreCase))
        {
            RowBackgroundColor = Color.FromArgb("#FFD54F"); // жёлтый
        }
        else
        {
            RowBackgroundColor = Color.FromArgb("#82E0AA");
        }
    }









    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

}




public class VartaValueBVK8 
{

    public string? Value { get; set; }


    public string? Code { get; set; }
    public string? Address { get; set; }



}


public class VartaFrameBVK8 
{ 

    public string? Index { get; set; }

    public string? SubIndex { get; set; }

    public string? Address { get; set; }

    public  string? Identifier { get; set; }

    public  bool? IsValid { get; set; }

    public string? Reserve { get; set; }


    public ObservableCollection<VartaValueBVK8> Values { get; set; } = new ObservableCollection<VartaValueBVK8>();
}

