using System.Collections.ObjectModel;
using System.ComponentModel;
using static System.Net.Mime.MediaTypeNames;

namespace skb_home;

public partial class BKNPage : ContentPage
{

    private readonly IBluetooth_service _bluetoothService;

   //глобальная памть
    private readonly List<LoopRowModel_BKN> _allLoops = new();

    // 8 строк, которые отображаются прямо сейчас на экране
    public ObservableCollection<LoopRowModel_BKN> CurrentBlockLoops { get; set; } = new();


    // Храним текущий выбранный сетевой адрес прибора (число от 1 до 15)
    private int _currentDeviceAddress = 1;


    //номер блока БКН
    private int BKN_modul = 1;


    // Флаг для блокировки повторного нажатия - для редактирования типа шлейфа Тип ШС
    private bool _isProcessing = false;

    //для кнопок
    private bool _isProcessing_next = false;

    private bool _isProcessing_prev = false;


    // токен отмены
    private CancellationTokenSource? _showBlockCts;

    private static readonly string[] BknIdentifierIndexes =
    {

     "000131A2", // 1
     "000231A3", // 2
     "000331A4", // 3
     "000431A5", // 4
     "000531A6", // 5
     "000631A7", // 6
     "000731A8", // 7
     "000831A9", // 8
     "000931AA", // 9
     "000A31AB", // 10
     "000B31AC", // 11
     "000C31AD", // 12
     "000D31AE", // 13
     "000E31AF", // 14
     "000F31B0"  // 15
    };


    private bool _isHeaderProcessingIdentifier = false;


    //переменная для перехода по блочному меню 
    private bool Page_OnStubTabClicked = false;

    private readonly Varta_832 _parentPage;


    public BKNPage(IBluetooth_service bluetoothService, Varta_832 parentPage)
	{

        _bluetoothService = bluetoothService;
        _parentPage = parentPage;
		InitializeComponent();

        //запуск приема -> Rx
        _bluetoothService.ReceiverData_Varta832();

        // главным источниом данных являеться эта страница
        // для <DataTemplate> - данных {Binding Number} и так далее 
        BindingContext = this; // где искать данные
                               //берем контейнер LoopsCollectionView(хамл) и источником данных для него являеться коллекция - CurrentBlockLoops
                               // тоесть подключение коллекции до визуального компонента CollectionView на екране

        //  LoopsCollectionView.ItemsSource = CurrentBlockLoops; // привязать таблицу хамл к коллекции с# - закомментировали
        //  потому что BindableLayout.ItemsSource="{Binding CurrentBlockLoops} используем в самом хамл



        //стираем данные
        DeviceAddressPicker.Items.Clear();
        // Заполняем адреса от 1 до 15 - заполнение через с#
        for (int adr = 1; adr <= 15; adr++)
        {
            DeviceAddressPicker.Items.Add($"{adr} - ВАРТА832");

        }
        //начальное значение в пикере
        DeviceAddressPicker.SelectedIndex = 0;
        //пишем начальное значение для считывания модуля БКН
        BtnReadCurrent.Text = $"Зчитати БКН {BKN_modul}";

        // Иницилизация глобальной памяти
        InitializeAllLoops();

        //отрисовка таблицы - вернее заполнение ее данными
        for (int i = 0; i < 8; i++)
        {
            CurrentBlockLoops.Add(_allLoops[i]);
        }



    }

    // переход на страницу
    protected override void OnAppearing()
    {
        base.OnAppearing();// базовая функция NET MAUI» - base обращается к родительскому классу (ContentPage).
        //отписка и подписка на странице

        _bluetoothService.DataReceivedFrameBKN -= OnDataReceivedFrameBKN;
        _bluetoothService.DataReceivedVarta832 -= AddTerminalText;
        _bluetoothService.DataReceivedIdentifierBKN -= IdentifierFrameBKN;
        _bluetoothService.DataReceivedFrameBKN += OnDataReceivedFrameBKN;
        _bluetoothService.DataReceivedVarta832 += AddTerminalText;
        _bluetoothService.DataReceivedIdentifierBKN += IdentifierFrameBKN;
        Title = "ВАРТА832 модуль БКН";

    }

    // уход со страницы
    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _bluetoothService.DataReceivedFrameBKN -= OnDataReceivedFrameBKN;
        _bluetoothService.DataReceivedVarta832 -= AddTerminalText;
        _bluetoothService.DataReceivedIdentifierBKN -= IdentifierFrameBKN;
        _showBlockCts?.Cancel();

    }



    //метод подписка для распаковки данных

    private void OnDataReceivedFrameBKN(VartaFrameBKN bkn) {

        MainThread.BeginInvokeOnMainThread(delegate () {

            if (bkn == null) return; // проверка на налл

            if (!int.TryParse(bkn.SubIndex, out int subindex)) return; // если не получилось привести к числу

            if (subindex == BKN_modul) // для памяти _allLoops - условие  можно и убрать т. к.  далее строчка
            {

                int blockStartIndex = (subindex - 1) * 8; //вычисляем ячейку памяти

                if (blockStartIndex < 0 || blockStartIndex + 7 >= _allLoops.Count) return; // условие выхода за пределы памяти

                for (int i = 0; i < 8; i++) // ложим данные по ячейкам глобальной памяти  _allLoops
                {

                    var row = _allLoops[blockStartIndex + i]; // создаем временную локальную переменную

                    if (i < bkn.Values.Count) //проверка есть ли такое количество и записываем тип ШС и его код, который лежи в первых 8 обьектах коллекции
                    {

                        row.TypeText = bkn.Values[i].Value; // записываем по индексам в глобальную память _allLoops , принятый по Bluetooth обьект bkn.Values[i].Value - Тип ШС(значение)
                        row.TypeCode = bkn.Values[i].Code; // также и код  этого ШС
                        row.Address = bkn.Values[i].Adress;


                    }
                    //аналогично только для Стан ШС, которые лежат в коллекции с 8 ячейки
                    int statusIdx = i + 8;

                    if (statusIdx < bkn.Values.Count) 
                    {

                        row.StatusText = bkn.Values[statusIdx].Value;
                        row.StatusCode = bkn.Values[statusIdx].Code;
                    
                    
                    }

                }


                ShowBlock(subindex);


            }


            //
           // if (subindex == BKN_modul) { ShowBlock(subindex); }
          



        });


    }




    //обработчик индификаторов

    private void IdentifierFrameBKN(VartaFrameBKN bkn)
    {

        MainThread.BeginInvokeOnMainThread(delegate () {


            if (bkn == null) return;

            string? current = bkn.Index?.Trim().ToUpperInvariant();

           // string? current = bkn.Index;
            if (string.IsNullOrEmpty(current)) return;

            // получаем индекс массива
            int cellIndex  = Array.IndexOf(BknIdentifierIndexes, current);

            if (cellIndex < 0 || cellIndex > 14) return;

            int bknNumber = cellIndex + 1;     // Номер БКН: 1..15

            //вычисляем ячейку памяти
         //   int modul_bkn = BKN_modul;

            
            int startIndex = (bknNumber - 1) * 8;
            // заполняем все 8 шлейфов
            for (int i = 0; i < 8; i++)
            {
                if (startIndex + i < _allLoops.Count) 
                { 
                    _allLoops[startIndex + i].Identifier = bkn.Identifier; 
                }

            }


        });





    }


    // иницилизация памяти
    private void InitializeAllLoops()
    {
        _allLoops.Clear();
        int number = 1;

        for (int bkn = 1; bkn <= 15; bkn++)
        {

            for (int loop = 1; loop <= 8; loop++)
            {


                _allLoops.Add(new LoopRowModel_BKN()
                {

                    Number = number,
                    Address = "null",
                    LoopNumber = loop,
                    Identifier = $"Ідентификатор БКН {bkn}",
                    TypeText = "null",
                    TypeCode = "null",
                    StatusText = "null",
                    StatusCode = "null"

                });

                number++;

            }


        }

    
    }

    // адресс ВАРТЫ
    private void OnDeviceAddressChanged(object sender, EventArgs e) 
    {

        if (DeviceAddressPicker.SelectedIndex >= 0) { _currentDeviceAddress = DeviceAddressPicker.SelectedIndex + 1; }
    
    
    
    }

    //  выбор модуля БКН
    private void ShowBlock(int blockIndex)
    {

        //вычисляем ячейку памяти 
        int modul_bkn = blockIndex;
        // стартовый индекс
        int startIndex = (modul_bkn  - 1) * 8;

        //вначале стираем коллекцию
        CurrentBlockLoops.Clear();


        //заполняем коллекцию, которая будет выводиться на экран
        for (int i = 0; i < 8; i++)
        {
            if (startIndex + i < _allLoops.Count) { CurrentBlockLoops.Add(_allLoops[startIndex + i]); }
   
        }

    }







    // переход по блочному меню
    //private async void OnStubTabClicked(object sender, EventArgs e) 
    //{


    //    if (Page_OnStubTabClicked) { return; }

    //    Page_OnStubTabClicked = true;

    //    try
    //    {

    //        if (sender is Button b)
    //        {

    //            if (b.Text == "БВШ")
    //            {

    //                if (Navigation.NavigationStack.Count > 1) { await Navigation.PopAsync(); }



    //            }
    //            else if (b.Text == "BVK")
    //            {



    //            }
    //            else if (b.Text == "БВК-8")
    //            {



    //            }


    //        }


    //    }
    //    catch (Exception)
    //    {

    //        throw;
    //    }
    //    finally
    //    {
    //        Page_OnStubTabClicked = false;
    //    }

        

    //}



    private async void OnStubTabClicked(object sender, EventArgs e)
    {


        if (Page_OnStubTabClicked) return;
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
                  //  await _parentPage.NavigateToBknAsync();
                    break;

                case "БВК-8":
                    b.BackgroundColor = Color.FromArgb("#777777");
                    await Task.Delay(200); // Короткая задержка для визуального эффекта
                    b.BackgroundColor = oldColor;
                    await _parentPage.NavigateToBvk8Async();
                    break;
            }



        }
        catch (Exception)
        {

           
        }
        finally
        {
            b.BackgroundColor = oldColor;
            Page_OnStubTabClicked = false;
        }

       
    }







    private async void OnClearClicked(object sender, EventArgs e)
    {

        //вычисляем ячейку памяти 
        int modul_bkn = BKN_modul;
        // проверка
        if (modul_bkn < 1 || modul_bkn > 15) return;
        // стартовый индекс
        int startIndex = (modul_bkn - 1) * 8;
        // проверка
        if (startIndex < 0 || startIndex + 8 > _allLoops.Count) return;


        bool confirm = await DisplayAlert("Очищення", $"Очистити дані БКН {modul_bkn}?", "Так", "Ні");
        if (!confirm) return;

        for (int i = 0; i < 8; i++)
        {

            _allLoops[startIndex + i].Identifier = "null";
            _allLoops[startIndex + i].TypeText = "null";
            _allLoops[startIndex + i].TypeCode = "null";
            _allLoops[startIndex + i].StatusText = "null";
            _allLoops[startIndex + i].StatusCode = "null";
            
        }


    }

    private async void OnSaveClicked(object sender, EventArgs e) => await DisplayAlert("Збереження", "Функція у розробці", "OK");



    //private async void OnSelectBshClicked(object sender,EventArgs e) { }
    //считывание блока БКН
    private async void OnReadCurrentBshClicked(object sender, EventArgs e)
    {
        if (_isProcessing) return;

        try
        {
            _isProcessing = true;
            BtnReadCurrent.IsEnabled = false;

            string cmd = BuildCommand(_currentDeviceAddress, BKN_modul);
            if (_bluetoothService != null)
            {
                await _bluetoothService.TransmitterData(cmd);
                await Task.Delay(180);
                await OnHeaderIdentifierClickedBKN_method();

            }

            await Task.Delay(150);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Помилка", $"Не вдалося зчитати БКН {BKN_modul}: {ex.Message}", "OK");
        }
        finally
        {
            _isProcessing = false;
            BtnReadCurrent.IsEnabled = true;
        }
    }


    //подготовка отправки команды Тх
    private string BuildCommand(int deviceAddress, int bknNumber)
    {
        byte[] frameBytes = null;

      
            // 1. Внутренний фрейм по протоколу для БВШ
            frameBytes = new byte[]
           {
                0x01,                        // 1. Read (тип операции: чтение = 0x01)
                (byte)deviceAddress,         // 2. Address (сетевой адрес прибора 1..16 из Picker-а)
                0x00, 0x00, 0x30, 0x28,      // 3. Index (запрос шлейфов БВШ)
                (byte)bknNumber,             // 4. Subindex (номер блока БВШ: 1, 2, 3 или 4)
                0x22                         // 5. Length (длина данных)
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








    // ввод значения
    private  void OnRemoteEntryChanged(object sender, TextChangedEventArgs e)
    {
        if (int.TryParse(e.NewTextValue, out int bkn) && bkn >= 1 && bkn <= 15)
        {
            BtnReadCurrent.Text = $"Зчитати БКН {bkn}";
            BKN_modul = bkn;


         //   Dispatcher.Dispatch(delegate () { ShowBlock(bkn); });
            _ = ScheduleShowBlockAsync(bkn);
            
        }
        else if (!string.IsNullOrEmpty(e.NewTextValue))
        {
            _ = DisplayAlert("Помилка", "Введіть дійсний номер від 1 до 15", "OK");
        }
    }

    // задача для токена отмена - для быстрого листания модулей БКН
    private async Task ScheduleShowBlockAsync(int bkn)// таймер отмены
    {
        _showBlockCts?.Cancel();
        _showBlockCts?.Dispose();

        var cts = new CancellationTokenSource();
        _showBlockCts = cts;

        try
        {
            await Task.Delay(500, cts.Token); // переход в catch  если пришла отмена до 500ms

            Dispatcher.Dispatch(delegate ()
            {
                if (!cts.IsCancellationRequested)
                {
                    ShowBlock(bkn);
                }
            });
        }
        catch (OperationCanceledException)
        {
            // Нажали раньше чем через 500 мс — предыдущий отложенный вызов просто отменён
        }
    }


    // Терминал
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

    private async void OnClearTerminalClicked(object sender, EventArgs args) { label4.Text = ""; }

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


    // кнопки по просмотру блоков БКН
    private  void OnPrevBknClicked(object sender, EventArgs e)
    {
        //  ChangeBknReview(-1); _isProcessing_next 

        if (_isProcessing_prev) return;

        _isProcessing_prev = true;


        try
        {

            int bkn_modul = BKN_modul;
            bkn_modul--;
          //  await Task.Delay(40);
            if (bkn_modul < 1) bkn_modul = 1;
            if (bkn_modul > 15) bkn_modul = 15;
            BKN_modul = bkn_modul;
            BtnReadCurrent.Text = $"Зчитати БКН {bkn_modul}";
            EntryRemoteBlockNumber.Text = BKN_modul.ToString();
           
          //  ShowBlock(BKN_modul);

        }
       
        finally { _isProcessing_prev = false; }


    }

    private  void OnNextBknClicked(object sender, EventArgs e)
    {

        if (_isProcessing_next) return;

        _isProcessing_next = true;


        try
        {

            int bkn_modul = BKN_modul;
            bkn_modul++;
            //  await Task.Delay(40);
            if (bkn_modul < 1) bkn_modul = 1;
            if (bkn_modul > 15) bkn_modul = 15;
            BKN_modul = bkn_modul;
            BtnReadCurrent.Text = $"Зчитати БКН {bkn_modul}";
            EntryRemoteBlockNumber.Text = BKN_modul.ToString();
            
            //  ShowBlock(BKN_modul);

        }

        finally { _isProcessing_next = false; }

    }


    // формирование строки для считывания идентификатора
    private string BuildIdentifierCommand_BKN(byte read, int deviceAddress, string indxstring, byte subindx, int len)
    {
        // переводим строку индекс в массив байт
        byte[] indx = new byte[indxstring.Length / 2];
        for (int i = 0; i < indx.Length; i++)
        {
            //конвертируем в 16 - hex(Substring - берет по 2 символа и потом их конвнртирует)
            indx[i] = Convert.ToByte(indxstring.Substring(i * 2, 2), 16);
        }

        // создаем динамический список байтов
        List<byte> list = new();
        // заполняем последовательно список 
        list.Add(read);
        list.Add((byte)deviceAddress);
        list.AddRange(indx);
        list.Add(subindx);
        list.Add((byte)len);

        byte[] frameBytes = list.ToArray(); //превращаем список в массив байтов
        //формируем чексумму
        int sum = 0;
        foreach (var b in frameBytes) { sum += b; }
        //вычесляем чексумму
        byte checksum = (byte)(sum & 0xFF);
        //создаем массив с учетом чексуммы
        byte[] end = new byte[frameBytes.Length + 1];
        // копируем из источника frameBytes  в массив еnd
        Array.Copy(frameBytes, 0, end, 0, frameBytes.Length);
        //добавляем последний байт чексумму
        end[end.Length - 1] = checksum;

        return BitConverter.ToString(end).Trim().Replace("-", "");
    }


    // задача для считывания идентификатора БКН
    private async Task OnHeaderIdentifierClickedBKN_method() 
    {

        try
        {
            byte read = 0x01;
            int bkn = BKN_modul;
            if (bkn < 1 || bkn > BknIdentifierIndexes.Length) return;
            string indexBKN = BknIdentifierIndexes[bkn - 1];

            string cmd = BuildIdentifierCommand_BKN(read, _currentDeviceAddress,indexBKN,0x0B,0x14);
            await _bluetoothService?.TransmitterData(cmd);

        }
        catch (Exception )
        {

            await DisplayAlert("Помилка","Не вдала спроба модуля БКН","ОК");
        }
    
    }

    //
    private async void OnHeaderIdentifierBKNClicked(object sender, EventArgs e) 
    {
        if (_isHeaderProcessingIdentifier) return;
           if (sender is not Button b) return;

        
            Color? oldColor = b.BackgroundColor;

        try
        {
            _isHeaderProcessingIdentifier = true;
            b.BackgroundColor = Colors.Azure;
            await Task.Delay(150);

            await Navigation.PushModalAsync(new IdentifierBKNPage( _bluetoothService, _allLoops, _currentDeviceAddress) );






        }
        catch (Exception)
        {

            await DisplayAlertAsync("Помилка","Не вдала спроба перейти на сторінку","ОК");
        }
        finally
        {
            b.BackgroundColor = oldColor;
            _isHeaderProcessingIdentifier = false;
        }
              

          
                
                
        

      //  await DisplayAlertAsync("Ідентифікатор", "Перейти до зміни ?", "Так", "Ні"); 
    }





}




public class LoopRowModel_BKN : INotifyPropertyChanged
{


    // номер порядковый
    public int Number { get; set; }


    // номер шлейфа
    public int LoopNumber { get; set; }

    //Адрес
    private string? _address = "null";

    public string? Address 
    {
        get { return _address; }

        set
        {
            _address = value;
            //согласно классу PropertyChangedEventArgs передаем строку, которая будет названием свойства, которую движок .NET MAUI будет перерисовывать
            OnPropertyChanged("Address");
        }
    
    }

    private string? _identifier = "null";

    public string? Identifier 
    {
        get { return _identifier; }

        set 
        { 
            _identifier = value;
            OnPropertyChanged("Identifier");
        }

       
    }

    private string? _typeText = "null";


    public string? TypeText 
    {
        get { return _typeText; }

        set 
        {
            _typeText = value;
            OnPropertyChanged("TypeText");
        }
    
    
    }



    private string? _typeCode = "null";

    public string? TypeCode 
    {

        get { return _typeCode; }

        set 
        {
            _typeCode = value;
            OnPropertyChanged("TypeCode");
        }
    
    }


    private string? _statusText = "null";

    public string? StatusText 
    {

        get { return _statusText; }

        set
        {
            _statusText = value;
            OnPropertyChanged("StatusText");
            UpdateRowColor();
        }
    }

    private string? _statusCode = "null";

    public string? StatusCode
    {
        get { return _statusCode; }

        set
        {
            _statusCode = value;
            OnPropertyChanged("StatusCode");
        }
    }


    private Color? _rowBackgroundColor = Color.FromArgb("#C8E6C9");

    public Color? RowBackgroundColor 
    {

        get { return _rowBackgroundColor; }
        set 
        {
            _rowBackgroundColor = value;
            OnPropertyChanged("RowBackgroundColor");
        }
       
    }

    private void UpdateRowColor()
    {

        if (string.IsNullOrEmpty(StatusText)) 
        {
            RowBackgroundColor = Color.FromArgb("#C8E6C9");
            return;

        }
      
        

        if (StatusText.Contains("ПОЖЕЖА", StringComparison.OrdinalIgnoreCase) || StatusText.Contains("УВАГА", StringComparison.OrdinalIgnoreCase))
        {
            // Критична пожежна тривога -> Червоний фон  ВІДКЛЮЧ.
            RowBackgroundColor = Color.FromArgb("#FF8A80");
        }
        else if (StatusText.Contains("К.З.", StringComparison.OrdinalIgnoreCase) ||
                 StatusText.Contains("ОБРИВ", StringComparison.OrdinalIgnoreCase) ||
                 StatusText.Contains("ВІДКЛЮЧ.", StringComparison.OrdinalIgnoreCase) ||
                 StatusText.Contains("ТРИВОГА", StringComparison.OrdinalIgnoreCase))
        {
            // Попередження / Несправність -> Жовтий фон
            RowBackgroundColor = Color.FromArgb("#FFD54F");
        }
        else
        {
            // Нормальні / робочі стани -> Зелений фон
            RowBackgroundColor = Color.FromArgb("#82E0AA");
        }
    }






    //событие которое должно быть реализовано в интерфейсе - INotifyPropertyChanged
    public event PropertyChangedEventHandler PropertyChanged;

    //внутренний метод который трегерит событие PropertyChangedEventHandler PropertyChanged и вызывает делегат
    protected void OnPropertyChanged(string data) { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(data) ); }

}









//Що робить { Binding Address }
//    у XAML?
//Коли у твоєму інтерфейсі з'являється рядок таблиці, движок MAUI створює об'єкт прив'язки для цього Label. У цей момент він каже:

//«Я бачу, що цей Label прив'язаний до властивості Address моделі LoopRowModel_BKN.

//Я автоматично підписуюся на подію PropertyChanged цього об'єкта і запам'ятовую ключове слово "Address"».

//Тобто { Binding Address } — це не просто пасивне відображення тексту, це активна підписка на подію зміни цієї конкретної властивості.

//*******************************************************************************


//С точки зрения стандартного паттерна событий и делегатов в C# (EventHandler<TEventArgs> / PropertyChangedEventHandler) всё устроено именно так:

//Первый аргумент(this) — источник события(sender): тот объект, который сгенерировал событие(конкретный экземпляр модели строки, у которого изменилось состояние).

//Второй аргумент(new PropertyChangedEventArgs(data)) — дополнительные данные события(e): объект, который несёт детали того,

//что именно произошло(в данном случае — PropertyName, то есть имя изменившегося свойства).

//В.NET это классическое разделение: «кто вызвал событие» (this) и «какие данные/подробности у этого события» (PropertyChangedEventArgs).



//  protected void OnPropertyChanged(string data) { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(data) ); }
//this говорит MAUI: «Событие произошло именно в объекте row5».

//new PropertyChangedEventArgs("Number") говорит MAUI: «В этом объекте row5 изменилось именно свойство Number».




public class VartaValueBKN 
{
    public string? Value { get; set; }

    public string? Code { get; set; }

    public string? Adress { get; set; }



}

public class VartaFrameBKN 
{
    public string? Index { get; set; }

    public string? SubIndex { get; set; }

    public string? Adress { get; set; }

    public string? Identifier { get; set; }


    public ObservableCollection<VartaValueBKN> Values { get; set; } = new();

}
