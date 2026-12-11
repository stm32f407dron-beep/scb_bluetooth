


using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;

using static Microsoft.Maui.ApplicationModel.Permissions;

//using static System.Net.Mime.MediaTypeNames;

namespace skb_home;

public partial class Varta_832 : ContentPage
{
    private readonly IBluetooth_service _bluetoothService;

    // Все 32 шлейфа в памяти - список типа LoopRowModel - память  для перезаписи обьекта ObservableCollection<LoopRowModel> CurrentBlockLoops
    private readonly List<LoopRowModel> _allLoops = new();

    // 8 строк, которые отображаются прямо сейчас на экране
    // Это корзина (источник данных) в памяти C#. В ней лежат 8 объектов LoopRowModel.
    public ObservableCollection<LoopRowModel> CurrentBlockLoops { get; set; } = new();

    // Текущий выбранный блок БША (1..4)
    private int _selectedBlock = 1;

    // Флаг режима выносных блоков
    private bool _isRemoteBshvMode = false;


    // Храним текущий выбранный сетевой адрес прибора (число от 1 до 15)
    private int _currentDeviceAddress = 1;

    // Флаг для обработки передачи и приема идентификатора
    public static   bool variableidentif = false;

    // Флаг для блокировки повторного нажатия - для идентификатора
    private bool _isProcessingidentif = false;


    // Флаг для блокировки повторного нажатия - для редактирования типа шлейфа Тип ШС
    private bool _isProcessingTypeEdit = false;

    //пока не используем
    private bool Bvsh_modul = false;

    // для предотвращения повторного создания страницы для БКН при повторном нажатии на вкладку - экземпляр страницы БКН
    private BKNPage? bKNPage;

    // для предотвращения повторного создания страницы для BVK при повторном нажатии на вкладку - экземпляр страницы BVK8
    private BVK8Page? bVK8Page;

    private bool Page_OnStubTabClicked = false;
    // поле для блочного меню - предотвращение повторного нажатия на вкладку
    private bool _isNavigatingTab;

    public Varta_832(IBluetooth_service bluetoothService)
    {
        _bluetoothService = bluetoothService;
        InitializeComponent();
        

        BindingContext = this; // взаимодействие этой страницы Varta_832 с хамл разметкой - привязка

        // Заполняем адреса от 1 до 15
        DeviceAddressPicker.Items.Clear(); // Очищает список перед заполнением, чтобы элементы не дублировались, если этот метод вызывается повторно.
        for (int addr = 1; addr <= 15; addr++)
        {
            //Хотя сама рамка и сам компонент Picker объявлены в XAML-разметке (Varta_832.xaml),
            //его содержимое (элементы списка от 1 до 16) динамически формируется и
            //добавляется с помощью кода на C#. В .NET MAUI это стандартный подход,
            //когда элементы выпадающего списка генерируются программно (через цикл for),
            //а не прописываются вручную статично в XAML.
            DeviceAddressPicker.Items.Add($"{addr} - ВАРТА832");
        }


        //Начальный выбор адреса №1
        DeviceAddressPicker.SelectedIndex = 0;

        // Создаем все 152 шлейфа и загружаем первые 8 (БВШ 1)
        InitializeAllLoops();// Здесь _allLoops наполняется 32-мя объектами через new LoopRowModel
        ShowBlock(1); // А вот здесь данные попадают на экран


        //Смысл этой команды:
        // LoopsCollectionView — это элемент таблицы из XAML.Свойство ItemsSource переводится как «источник элементов».
        //Этой строчкой вы говорите таблице на экране:
        //«Твои строки лежат вот в этой коллекции CurrentBlockLoops. Смотри в неё и отображай всё, что там есть». - как бы мост связка 
        // коллекции CurrentBlockLoops с хамл разметкой

       LoopsCollectionView.ItemsSource = CurrentBlockLoops;

        // Прием кадра от Bluetooth
        // Подписка на обработчик по БВШ и БВШВ
        //_bluetoothService.DataReceivedFrame += delegate (VartaFrame frame)
        //{
        //    MainThread.BeginInvokeOnMainThread(() =>
        //    {
        //        UpdateDataFromFrame(frame);
        //    });
        //};
        //// Запускаем прием
        //_bluetoothService.ReceiverData_Varta832();
        //// подписка на вывод строки данных в терминал
        //_bluetoothService.DataReceivedVarta832 += AddTerminalText;



        // обработчик индетификатора
        //_bluetoothService.DataReceivedIdentifier += delegate (VartaFrame identif)
        //{
        //    MainThread.BeginInvokeOnMainThread(delegate {

        //        // Пробуем перевести субиндекс от прибора в число (например, 1..8)
        //        if (int.TryParse(identif.SubIndex, out int subIndex))
        //        {
        //            int arrayIndex = 0;

        //            if (_isRemoteBshvMode)
        //            {
        //                // Для выносных блоков: 
        //                // Базовое смещение для блока (первый блок _selectedBlock = 1 дает 0, второй 8 и т.д.)
        //                // И плюс 32 (так как первые 32 ячейки заняты базовыми шлейфами)
        //                int blockOffset = (_selectedBlock - 1) * 8;
        //                int baseAbsoluteIndex = 32 + blockOffset;

        //                // Субиндекс от прибора идет с 1, поэтому переводим в локальный индекс (subIndex - 1)
        //                arrayIndex = baseAbsoluteIndex + (subIndex - 1);
        //            }
        //            else
        //            {
        //                // Для базовых блоков шлейфы идут с 1 по 32
        //                arrayIndex = subIndex - 1;
        //            }

        //            if (arrayIndex >= 0 && arrayIndex < _allLoops.Count)
        //            {
        //                var row = _allLoops[arrayIndex];

        //                if (!string.IsNullOrEmpty(identif.Identifier))
        //                {
        //                    row.Identifier = identif.Identifier;
        //                }

        //            //   row.Identifier = identif.Identifier;
        //                variableidentif = true;
        //            }
        //        }
        //    });
        //};



        //
    }




    private void OnDataReceivedFrame(VartaFrame frame)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateDataFromFrame(frame);
        });
    }

    private void OnDataReceivedVarta832(string text)
    {
        AddTerminalText(text);
    }

    private void OnDataReceivedIdentifier(VartaFrame identif)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (int.TryParse(identif.SubIndex, out int subIndex))
            {
                int arrayIndex = 0;

                if (_isRemoteBshvMode)
                {
                    int blockOffset = (_selectedBlock - 1) * 8;
                    int baseAbsoluteIndex = 32 + blockOffset;
                    arrayIndex = baseAbsoluteIndex + (subIndex - 1);
                }
                else
                {
                    arrayIndex = subIndex - 1;
                }

                if (arrayIndex >= 0 && arrayIndex < _allLoops.Count)
                {
                    var row = _allLoops[arrayIndex];

                    if (!string.IsNullOrEmpty(identif.Identifier))
                    {
                        row.Identifier = identif.Identifier;
                    }

                    variableidentif = true;
                }
            }
        });
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        _bluetoothService.DataReceivedFrame -= OnDataReceivedFrame;
        _bluetoothService.DataReceivedVarta832 -= OnDataReceivedVarta832;
        _bluetoothService.DataReceivedIdentifier -= OnDataReceivedIdentifier;

        _bluetoothService.DataReceivedFrame += OnDataReceivedFrame;
        _bluetoothService.DataReceivedVarta832 += OnDataReceivedVarta832;
        _bluetoothService.DataReceivedIdentifier += OnDataReceivedIdentifier;

        _bluetoothService.ReceiverData_Varta832();
        Title = "ВАРТА832 модуль БВШ(В)";
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _bluetoothService.DataReceivedFrame -= OnDataReceivedFrame;
        _bluetoothService.DataReceivedVarta832 -= OnDataReceivedVarta832;
        _bluetoothService.DataReceivedIdentifier -= OnDataReceivedIdentifier;
    }





















    // начальная иницилизация
    // Используем List<LoopRowModel> _allLoops  как кэш для начальной иницилизации
    // Список _allLoops у нас спрятан глубоко в логике (private readonly List<LoopRowModel>).
    // Он напрямую к XAML вообще не привязан.
    // В динамике для обновлении страницы хамл не используеться так как не реализует интерфейс  INotifyCollectionChanged
    //просто потом в ShowBlock(1); идет перезапись  CurrentBlockLoops.Add(_allLoops[startIndex + i]); - обьектов List в ObservableCollection
    private void InitializeAllLoops()
    {
        _allLoops.Clear();
        int total = 1;
        for (int bsh = 1; bsh <= 19; bsh++)
        {
            for (int loop = 1; loop <= 8; loop++)
            {
                _allLoops.Add(new LoopRowModel
                {
                    Number = total,
                    Address = "null",
                    LoopNumber = loop,
                    Identifier = "null",
                    TypeText = "null",
                    TypeCode = "null",
                    StatusText = "null",
                    StatusCode = "null",
                    BufferTypeText = "null",
                    BufferTypeCode = "null"
                });
                total++;
            }
        }
    }

   

    //
    private void ShowBlock(int blockIndex)
    {
        _selectedBlock = blockIndex; // Сохраняем номер (1..4 для БВШ или 1..15 для БВШВ)
        CurrentBlockLoops.Clear();

        int startIndex = 0;
        if (_isRemoteBshvMode)
        {
            // Выносные блоки БВШВ начинаются с 32-го элемента в _allLoops (по 8 шлейфов)
            startIndex = 32 + (_selectedBlock - 1) * 8;
        }
        else
        {
            // Базовые блоки БВШ (1..4)
            startIndex = (_selectedBlock - 1) * 8;
        }

        for (int i = 0; i < 8; i++)
        {
            if (startIndex + i < _allLoops.Count)
            {
                CurrentBlockLoops.Add(_allLoops[startIndex + i]); // выводим на экран 8 шлейфов выбранного блока
            }
        }

        UpdateBlockButtonsUI();
    }



    //
    private void UpdateBlockButtonsUI()
    {
        if (_isRemoteBshvMode) return; // Выходим сразу, если включен режим выносных блоков
        BtnBsh1.BackgroundColor = _selectedBlock == 1 ? Color.FromArgb("#2C2305") : Color.FromArgb("#E0DFD8");
        BtnBsh1.TextColor = _selectedBlock == 1 ? Colors.White : Color.FromArgb("#333333");

        BtnBsh2.BackgroundColor = _selectedBlock == 2 ? Color.FromArgb("#2C2305") : Color.FromArgb("#E0DFD8");
        BtnBsh2.TextColor = _selectedBlock == 2 ? Colors.White : Color.FromArgb("#333333");

        BtnBsh3.BackgroundColor = _selectedBlock == 3 ? Color.FromArgb("#2C2305") : Color.FromArgb("#E0DFD8");
        BtnBsh3.TextColor = _selectedBlock == 3 ? Colors.White : Color.FromArgb("#333333");

        BtnBsh4.BackgroundColor = _selectedBlock == 4 ? Color.FromArgb("#2C2305") : Color.FromArgb("#E0DFD8");
        BtnBsh4.TextColor = _selectedBlock == 4 ? Colors.White : Color.FromArgb("#333333");

        BtnReadCurrent.Text = $"Зчитати поточний БВШ {_selectedBlock}";
    }

    //
    // Клик по основным блокам (БВШ 1..4) -базовый режим
    private void OnSelectBshClicked(object sender, EventArgs e)
    {
        _isRemoteBshvMode = false; // Выключаем режим выносных

        // Сбрасываем цвет кнопки БВШВ в обычный
        BtnBshvMode.BackgroundColor = Color.FromArgb("#E0DFD8");
        BtnBshvMode.TextColor = Color.FromArgb("#333");

        if (sender is Button btn)
        {
            if (btn == BtnBsh1) ShowBlock(1);
            else if (btn == BtnBsh2) ShowBlock(2);
            else if (btn == BtnBsh3) ShowBlock(3);
            else if (btn == BtnBsh4) ShowBlock(4);
        }

        // Обновляем текст главной кнопки
        BtnReadCurrent.Text = $"Зчитати поточний БВШ {_selectedBlock}";
        UpdateBlockButtonsUI(); // Обновляет подсветку кнопок БВШ 1..4
    }


    // Клик по кнопке «БВШВ» в ленте прокрутки
    private void OnBshvModeClicked(object sender, EventArgs e)
    {
        _isRemoteBshvMode = true;

        // Подсвечиваем кнопку БВШВ активным цветом
        BtnBshvMode.BackgroundColor = Color.FromArgb("#2C2305");
        BtnBshvMode.TextColor = Colors.White;

        // Сбрасываем подсветку основных кнопок БВШ 1..4
        BtnBsh1.BackgroundColor = Color.FromArgb("#E0DFD8"); BtnBsh1.TextColor = Color.FromArgb("#333");
        BtnBsh2.BackgroundColor = Color.FromArgb("#E0DFD8"); BtnBsh2.TextColor = Color.FromArgb("#333");
        BtnBsh3.BackgroundColor = Color.FromArgb("#E0DFD8"); BtnBsh3.TextColor = Color.FromArgb("#333");
        BtnBsh4.BackgroundColor = Color.FromArgb("#E0DFD8"); BtnBsh4.TextColor = Color.FromArgb("#333");

        int remoteNum = 1;
        //считываем поле 
        if (int.TryParse(EntryRemoteBlockNumber.Text, out int val))
        {

            if (val >= 1 && val <= 15)
            {
                remoteNum = val;
            }

            
        }
        _selectedBlock = remoteNum;
        // Сразу выводим данные из кэша для этого выносного блока на экран
        ShowBlock(_selectedBlock);


        BtnReadCurrent.Text = $"Зчитати виносний БВШВ {remoteNum}";
    }

    // Событие при изменении цифры в Entry для выносных блоков
    private void OnRemoteEntryChanged(object sender, TextChangedEventArgs e)
    {
        // Проверяем: если мы находимся в режиме БВШВ И введенный текст удается перевести в число...
        if (_isRemoteBshvMode && int.TryParse(e.NewTextValue, out int remoteNum))
        {
            if (remoteNum >= 1 && remoteNum <= 15)
            {
                BtnReadCurrent.Text = $"Зчитати виносний БВШВ {remoteNum}";
                _selectedBlock = remoteNum; // Обновляем выбранный выносной блок
            }
        }
    }





    // Обновление данных из пришедшего кадра VartaFrame - обработчик события DataReceivedFrame

    private void UpdateDataFromFrame(VartaFrame frame)
    {
        if (frame == null || frame.Values == null) return;
        if (!int.TryParse(frame.SubIndex, out int subIndex)) return;

        //frame.Exists
        Bvsh_modul = frame.Exists; // Сохраняем флаг наличия блока/модуля BSVH


        int startIndex = 0;
        bool isFrameRemote = (frame.Index == "00003024"); //выбор статуса по индексу 00003024 - выносные блоки БВШВ

        // вычисляем значение в памяти для БВШ и БВШВ
        if (isFrameRemote)
        {
            startIndex = 32 + (subIndex - 1) * 8;
        }
        else
        {
            startIndex = (subIndex - 1) * 8;
        }

        if (startIndex < 0 || startIndex + 7 >= _allLoops.Count) return;

        for (int i = 0; i < 8; i++)
        {
            var row = _allLoops[startIndex + i];

            if (i < frame.Values.Count)
            {
                row.TypeText = frame.Values[i].Value;
                row.TypeCode = frame.Values[i].Code;
                row.Address = frame.Values[i].Adress;


                // ⭐ ПЕРЕВІРКА ПРИ ЗЧИТУВАННІ:
                // Якщо буферний код збігається з реальним кодом на приладі (або якщо буфер пустий/"null"),
                // це означає, що зміну застосовано/скасовано — знімаємо прапорець модифікації (решітку).
                if (row.BufferTypeCode == "null" || row.BufferTypeCode == row.TypeCode)
                {
                    row.IsTypeModified = false;
                }
                else
                {
                    // Якщо буфер відрізняється від приладу — залишаємо прапорець активним (решітка залишається)
                    row.IsTypeModified = true;
                }





            }

            int statusIdx = i + 8;
            if (statusIdx < frame.Values.Count)
            {
                row.StatusText = frame.Values[statusIdx].Value;
                row.StatusCode = frame.Values[statusIdx].Code;
            }
        }

      


        // Если пришедший кадр совпадает с тем, что сейчас реально открыто на экране — обновляем таблицу
        if (isFrameRemote == _isRemoteBshvMode && subIndex == _selectedBlock)
        {
            ShowBlock(_selectedBlock);
        }
    }








  
    // Считывание   блоков  БВШ(В)

    private async void OnReadCurrentBshClicked(object sender, EventArgs e)
    {
        try
        {
            // Передаем значения внутрь метода через аргументы
            string cmd = BuildCommand(_currentDeviceAddress, _selectedBlock);

            await _bluetoothService?.TransmitterData(cmd);

            await Task.Delay(150);

            await OnHeaderIdentifierClicked_method();

        }
        catch (Exception ex)
        {
            await DisplayAlert("Помилка", $"Не вдалося зчитати БВШ {_selectedBlock}: {ex.Message}", "OK");
        }
    }



    // функция красный крест стирание
   
    private async void OnAddressConfigClicked(object sender, EventArgs e)
    {
        int blockNumber = _selectedBlock;
        bool isRemote = _isRemoteBshvMode;

        // Перевірка діапазону: для бази 1..4, для виносних 1..15
        bool isValid = isRemote ? (blockNumber >= 1 && blockNumber <= 15) : (blockNumber >= 1 && blockNumber <= 4);

        if (isValid)
        {
            // Рахуємо стартовий індекс у масиві _allLoops так само, как і в ShowBlock
            int startIndex = isRemote
                ? 32 + (blockNumber - 1) * 8
                : (blockNumber - 1) * 8;

            CurrentBlockLoops.Clear();
            for (int i = 0; i < 8; i++)
            {
                int targetIndex = startIndex + i;
                if (targetIndex < _allLoops.Count)
                {
                    // Очищаємо дані в загальному сховищі
                    _allLoops[targetIndex].Address = "null";
                    _allLoops[targetIndex].TypeText = "null";
                    _allLoops[targetIndex].TypeCode = "null";
                    _allLoops[targetIndex].StatusText = "null";
                    _allLoops[targetIndex].StatusCode = "null";
                    _allLoops[targetIndex].Identifier = "null";
                    _allLoops[targetIndex].BufferTypeText = "null";
                    _allLoops[targetIndex].BufferTypeCode = "null";


                    // Додаємо назад в екранну колекцію для оновлення UI
                    CurrentBlockLoops.Add(_allLoops[targetIndex]);
                }
            }

            string blockTypeStr = isRemote ? $"виносний БВШВ {blockNumber}" : $"базовий БВШ {blockNumber}";
            await DisplayAlert("Видалення", $"Видалено успішно для блоку: {blockTypeStr}", "OK");
        }
        else
        {
            await DisplayAlert("Видалення", "НЕ видалено, блок поза межами допустимого діапазону", "OK");
        }
    }



    // запись адреса
    private void OnDeviceAddressChanged(object sender, EventArgs e)
    {
        if (DeviceAddressPicker.SelectedIndex >= 0)
        {
            // Индекс 0 соответствует адресу 1, индекс 1 — адресу 2 и т.д.
            _currentDeviceAddress = DeviceAddressPicker.SelectedIndex + 1;
        }
    }

    // подготовка к отсылке команды базовых и выносных блоков БВШ
    private string BuildCommand(int deviceAddress, int bshNumber)
    {
        byte[] frameBytes = null;

        if (!_isRemoteBshvMode)
        {
            // 1. Внутренний фрейм по протоколу для БВШ
             frameBytes = new byte[]
            {
                0x01,                        // 1. Read (тип операции: чтение = 0x01)
                (byte)deviceAddress,         // 2. Address (сетевой адрес прибора 1..16 из Picker-а)
                0x00, 0x00, 0x31, 0x00,      // 3. Index (запрос шлейфов БВШ)
                (byte)bshNumber,             // 4. Subindex (номер блока БВШ: 1, 2, 3 или 4)
                0x20                         // 5. Length (длина данных)
            };



        }
        else {

            // 1. Внутренний фрейм по протоколу для БВШВ
             frameBytes = new byte[]
            {
                0x01,                        // 1. Read (тип операции: чтение = 0x01)
                (byte)deviceAddress,         // 2. Address (сетевой адрес прибора 1..16 из Picker-а)
                0x00, 0x00, 0x30, 0x24,      // 3. Index (запрос шлейфов БВШВ)
                (byte)bshNumber,             // 4. Subindex (номер блока БВШВ: 1, 2, 3 или 4)
                0x20                         // 5. Length (длина данных)
            };

        }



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


    // подготовка к отсылке команды идентфикаторов базовых блоков БВШ
    private string BuildIdentifierCommand(byte read,int deviceAddress,string indxstring, byte subindx,int len)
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
        Array.Copy(frameBytes,0,end,0,frameBytes.Length);
        //добавляем последний байт чексумму
        end[end.Length - 1] = checksum;

        return BitConverter.ToString(end).Trim().Replace("-","");
    }

    //
    private async void OnSaveClicked(object sender, EventArgs e) => await DisplayAlert("Збереження", "Функція у розробці", "OK");

    // Задача для открытия страницы по кнопке меню
    //private async Task OpenTabPageAsync(Page? targetPage)
    //{
    //    if (targetPage == null) return;

    //    // Не пушим страницу поверх самой себя, если она уже на вершине стека
    //    if (Navigation.NavigationStack.LastOrDefault() != targetPage)
    //    {
    //        await Navigation.PushAsync(targetPage);
    //    }
    //}

    // задача для открытия страницы по кнопке меню с проверкой наличия страницы в стеке навигации
    //private async Task OpenTabPageAsync(Page? targetPage)
    //{
    //    // Проверяем, что страница не null
    //    if (targetPage == null) return;

    //    // Если страница уже есть где-то в стеке навигации — не делаем PushAsync поверх
    //    if (Navigation.NavigationStack.Contains(targetPage))
    //        return;
    //    // Если страница не в стеке — пушим её
    //    await Navigation.PushAsync(targetPage);
    //}

    //

    public async Task ReturnToVartaAsync()
    {
        var stack = Navigation.NavigationStack;
        int targetIndex = -1;

        for (int i = 0; i < stack.Count; i++)
        {
            if (ReferenceEquals(stack[i], this))
            {
                targetIndex = i;
                break;
            }
        }

        if (targetIndex == -1 || targetIndex == stack.Count - 1)
            return;

        // Удаляем страницы выше Varta_832, даже если до этого был «пин-понг» между БКН и БВК-8
        for (int i = stack.Count - 1; i > targetIndex; i--)
        {
            Navigation.RemovePage(stack[i]);
        }

        await Task.CompletedTask;
    }









    private async Task OpenTabPageAsync(Page? targetPage)
    {
        if (targetPage == null) return;

        var stack = Navigation.NavigationStack;
        int existingIndex = -1;

        for (int i = 0; i < stack.Count; i++)
        {
            if (ReferenceEquals(stack[i], targetPage))
            {
                existingIndex = i;
                break;
            }
        }

        // 1. Страницы нет в стеке — просто пушим её наверх
        if (existingIndex == -1)
        {
            await Navigation.PushAsync(targetPage);
            return;
        }

        // 2. Страница уже самая верхняя — ничего делать не нужно
        if (existingIndex == stack.Count - 1)
            return;

        // 3. Страница есть ниже в стеке — убираем страницы поверх неё, чтобы вернуться к ней
        for (int i = stack.Count - 1; i > existingIndex; i--)
        {
            var pageAbove = stack[i];
            if (!ReferenceEquals(pageAbove, targetPage))
            {
                Navigation.RemovePage(pageAbove);
            }
        }
    }







    //

    // Навигация к странице БКН
    public async Task NavigateToBknAsync()
    {
        if (_isNavigatingTab) return;
        _isNavigatingTab = true;
        try
        {
            // проверяем, создана ли страница БКН, если нет — создаем, если уже есть — используем существующую
            bKNPage ??= new BKNPage(_bluetoothService, this);
            await OpenTabPageAsync(bKNPage);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Помилка", $"Не вдалося перейти на вкладку БКН: {ex.Message}", "OK");
        }   
        finally
        {
            _isNavigatingTab = false;
        }
    }
    // Навигация к странице БВК-8
    public async Task NavigateToBvk8Async()
    {
        if (_isNavigatingTab) return;
        _isNavigatingTab = true;
        try
        {
            bVK8Page ??= new BVK8Page(_bluetoothService, this);
            await OpenTabPageAsync(bVK8Page);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Помилка", $"Не вдалося перейти на вкладку БВК-8: {ex.Message}", "OK");
        }
        finally
        {
            _isNavigatingTab = false;
        }
    }









    // переход по блокам  меню
    //private async void OnStubTabClicked(object sender, EventArgs e)
    //{
        
    //    if (Page_OnStubTabClicked) return;

    //    try
    //    {
    //        Page_OnStubTabClicked = true;

    //        if (sender is Button b)
    //        {

    //            string tabName = b.Text;

    //            if (tabName == "БКН")
    //            {


    //                var sw = System.Diagnostics.Stopwatch.StartNew();
    //                //проверка была ли уже создана страница БКН, если нет создаем, а если не налл то оставляем как есть
    //                bKNPage ??= new BKNPage(_bluetoothService, this);
    //                System.Diagnostics.Debug.WriteLine($"Create BKNPage: {sw.ElapsedMilliseconds} ms");
    //                // проверка не открыта ли она сейчас. Метод LastOrDefault() берет последний элемент из стека страниц и сравнивает с текущей страницей
    //                if (Navigation.NavigationStack.LastOrDefault() != bKNPage)
    //                {
    //                    await Navigation.PushAsync(bKNPage);
    //                    System.Diagnostics.Debug.WriteLine($"After PushAsync: {sw.ElapsedMilliseconds} ms");
    //                }


    //            }

    //            else if (tabName == "BVK")
    //            {
    //                // Логіка для BVK
                  


    //            }
    //            else if (tabName == "БВК-8")
    //            {
    //                // Проверка была ли уже создана страница БВК-8, если нет создаем, а если не налл то оставляем как есть
    //                bVK8Page ??= new BVK8Page(_bluetoothService, this);
    //                // Если страница БВК-8 уже открыта, то не создаем новую, а оставляем текущую
    //                if (Navigation.NavigationStack.LastOrDefault() != bVK8Page) { await Navigation.PushAsync(bVK8Page); }


    //            }
    //            else if (tabName == "Реле")
    //            {
    //                // Логіка для Реле
    //            }
    //            else if (tabName == "Віртуальні ключі")
    //            {
    //                // Логіка для Віртуальних ключів
    //            }
    //            else if (tabName == "CIE")
    //            {
    //                // Логіка для CIE
    //            }
    //            else if (tabName == "Configuration of loops from a file")
    //            {
    //                // Логіка для завантаження конфігурації з файлу
    //            }
    //            else
    //            {
    //                // Універсальна заглушка для інших
    //                await DisplayAlert("Вкладка", $"Розділ '{tabName}' у розробці", "OK");
    //            }

               

    //        }



    //    }
    //    catch (Exception ex)
    //    {
    //        await DisplayAlert("Помилка", $"Не вдалося перейти на вкладку: {ex.Message}", "OK");
           
    //    }
    //    finally { Page_OnStubTabClicked = false; }  


    //}

    //
    private async void OnStubTabClicked(object sender, EventArgs e)
    {

        if (Page_OnStubTabClicked) return; // Блокируем повторное нажатие, если уже выполняется навигация

        if (sender is not Button b) return;

        Page_OnStubTabClicked = true;

       

        Color? oldColor = b.BackgroundColor;


        try
        {

          

            switch (b.Text)
            {
                case "БКН":
                    b.BackgroundColor = Color.FromArgb("#777777");
                    await Task.Delay(200); // Короткая задержка для визуального эффекта
                    b.BackgroundColor = oldColor;
                    await NavigateToBknAsync();
                    break;

                case "БВК-8":
                    b.BackgroundColor = Color.FromArgb("#777777");
                    await Task.Delay(200); // Короткая задержка для визуального эффекта
                    b.BackgroundColor = oldColor;
                    await NavigateToBvk8Async();
                    break;

                case "БВШ":
                    if (Navigation.NavigationStack.Count > 1)
                        await Navigation.PopAsync();
                    break;

                default:
                    await DisplayAlert("Вкладка", $"Розділ '{b.Text}' у розробці", "OK");
                    break;
            }



        }
        catch (Exception)
        {

           
        }
        finally
        {
            b.BackgroundColor = oldColor;
            Page_OnStubTabClicked = false; // Разблокируем после завершения навигации
        }

       
    }








    // Терминал
    private async void OnTerminalToggled(object sender, ToggledEventArgs e)
    {
        if (e.Value)
        {
            TerminalBorder.IsVisible = true;
            TerminalBorder.Opacity = 0;
            await TerminalBorder.FadeTo(1, 200);
            label4.Text = $"[{DateTime.Now:HH:mm:ss}] Термінал активовано\n";
        }
        else
        {
            await TerminalBorder.FadeTo(0, 200);
            TerminalBorder.IsVisible = false;
        }
    }

    // Очистка терминала
    private void OnClearTerminalClicked(object sender, EventArgs e) => label4.Text = "";
    // Добавление текста в терминал
    public void AddTerminalText(string text)
    {
        if (TerminalSwitch?.IsToggled != true) return;
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (label4 == null || scrollView == null) return;
            label4.Text += $"[{DateTime.Now:HH:mm:ss}] {text}\n";
            scrollView.ScrollToAsync(label4, ScrollToPosition.End, animated: true);
        });
    }

    [Obsolete]
    private async void OnSettingsClicked(object sender, EventArgs e) => await DisplayAlert("Налаштування", "Функція у розробці", "OK");




    //считывание идентификаторов БВШ 1..4 и БВШВ 1..15
    private async void OnHeaderIdentifierClicked(object sender, EventArgs e)
    {
        if (_isProcessingidentif) return;

        try
        {

            _isProcessingidentif = true;
           // await Navigation.PushModalAsync(new EditTypesPopup(this, CurrentBlockLoops, _bluetoothService, _currentDeviceAddress, _allLoops, _isRemoteBshvMode));
            await Navigation.PushModalAsync(new IdentifierPage(this, CurrentBlockLoops, _bluetoothService, _currentDeviceAddress, _allLoops, _isRemoteBshvMode, _selectedBlock));

        }
        catch (Exception ex)
        {
            await DisplayAlert("Помилка", "Не вдалося перейти до Indef", "OK");
        }
        finally
        {
            _isProcessingidentif = false;
        }
    }
    //

    private async Task OnHeaderIdentifierClicked_method()
    {
       

        try
        {
            
            // Вычисляем смещение блока (для 1-го блока = 0, для 2-го = 8 и т.д.)
            //   byte block = (byte)((_selectedBlock - 1) * 8);
            byte block = 0;
            //  string indxstring = _isRemoteBshvMode == true ? "01012102" : "00003014";


            string indxstring;
            if (_isRemoteBshvMode)
            {
                // Формируем индекс для выносного блока: 01 + номер блока в HEX (2 знака) + 2102
                // Например, для блока 1: "01" + "01" + "2102" = "01012102"
                // Для блока 2: "01" + "02" + "2102" = "01022102"
                indxstring = $"01{_selectedBlock:X2}2102";

            }
            else
            {
                // Для базовых блоков индекс всегда единый
                indxstring = "00003014";
                block = (byte)((_selectedBlock - 1) * 8);
            }


            int device = 9; // Цикл от 1 до 8 (ровно 8 шлейфов в блоке)
            byte read = 0x01;
            int len = 0x14;

            string cmd2;

            // ВАЖНО: Перед началом всего цикла делаем переменную true, 
            // чтобы первый запрос полетел сразу без ожидания
            variableidentif = true;

            for (byte i = 1; i < device; i++)
            {
                // Работа при variableidentif = true (ждем подтверждения или отправляем следующий)
                if (variableidentif)
                {
                    // Сначала сбрасываем флаг перед отправкой нового запроса
                    variableidentif = false;

                    // Формируем и отправляем команду для текущего шлейфа (block + i)
                    //  cmd2 = BuildIdentifierCommand(read, _currentDeviceAddress, "00003014", (byte)(block + i), len);
                    cmd2 = BuildIdentifierCommand(read, _currentDeviceAddress, indxstring, (byte)(block + i), len);
                    await _bluetoothService?.TransmitterData(cmd2);
                }

                // Ожидание ответа от прибора с защитой от зависания (таймаут)
                int timeoutCounter = 0;
                bool received = false;

                while (timeoutCounter < 30) // 30 раз по 50мс = 1.5 секунды ожидания максимум на один шлейф
                {
                    if (variableidentif) // Если прибор прислал ответ и обработчик поднял флаг
                    {
                        received = true;
                        break;
                    }
                    await Task.Delay(10); // 50
                    timeoutCounter++;
                }

                // Если вышло время, а прибор так и не ответил
                if (!received)
                {
                    await DisplayAlert("Помилка", $"Прилад не відповів на шлейф {block + i}", "OK");
                    return;
                }

                // МАЛЕНЬКАЯ ПАУЗА МЕЖДУ ЗАПРОСАМИ: 
                // Дает Bluetooth-модулю и контроллеру прибора «вдохнуть» и не захлебнуться потоком байтов
                await Task.Delay(20); // 50
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Помилка", "Не вдалося зчитати Indef", "OK");
        }
        finally
        {
          
        }
    }










    //

    // переход на редактирование типа шлейфа Тип ШС
    private async void OnHeaderTypeClicked(object sender, EventArgs e)
    {


        if (_isProcessingTypeEdit) return; // защита от повторного нажатия кнопки   TransmitterData


        //await _bluetoothService.TransmitterData("010100002101010126");

        //return;


        try
        {
            _isProcessingTypeEdit = true; // Блокуємо кнопку

            // Відкриваємо попап і чекаємо, поки користувач його закриє
            await Navigation.PushModalAsync(new EditTypesPopup(this, CurrentBlockLoops, _bluetoothService, _currentDeviceAddress, _allLoops, _isRemoteBshvMode));

           
            
        }
        catch (Exception ex)
        {
            await DisplayAlert("Помилка", $"Не вдалося відкрити редагування типів: {ex.Message}", "OK");
        }
        finally
        {
            // Обов'язково знімаємо блокування у будь-якому випадку (навіть якщо сталася помилка)
            _isProcessingTypeEdit = false;
        }



    }

}


// Модель строки шлейфа
// Класс, который реализует интерфейс INotifyPropertyChanged
// для уведомления об изменениях свойств, что позволяет обновлять UI при изменении данных.
// Именно для этого и существует интерфейс INotifyPropertyChanged - данамическое взаимодействие с хамл страницей.

//   Браво! Вы поняли всё абсолютно точно, на 100%!Вы только что своими словами описали классический паттерн реактивного связывания
//   данных(Data Binding) в.NET MAUI:Давайте закрепим эту логическую цепочку, чтобы не осталось ни тени сомнения:Фоновый поток отработал:
//   Собрал полезную нагрузку и вызвал DataReceivedFrame?.Invoke(frame);.   Главный поток вызвал обработчик:
//   Через MainThread.BeginInvokeOnMainThread управление переходит в метод UpdateDataFromFrame(frame).
//    Код меняет свойства объектов в цикле for:Когда строка row.TypeText = frame.Values[i].Value; 
//    меняет тип — срабатывает сеттер TypeText - вызывается OnPropertyChanged("TypeText") 
//    - движок MAUI обновляет текст колонки «Тип ШС».   Когда строка row.TypeCode = ... меняет код —
//    вызывается OnPropertyChanged("TypeCode") - обновляется колонка кода.Когда строка row.StatusText =
//    frame.Values[statusIdx].Value; меняет состояние — срабатывает сеттер StatusText, вызывается OnPropertyChanged("StatusText") -
//    обновляется колонка статуса(«НОРМА», «Пожежа» и т.д.).   Тут же вызывается UpdateRowColor() - меняется RowBackgroundColor 
//    - вызывается OnPropertyChanged("RowBackgroundColor") - MAUI перекрашивает всю строку таблицы!
//    Каждое свойство с OnPropertyChanged() — это как сигнальная ракета: как только в цикле меняется его значение, MAUI ловит сигнал
//    и мгновенно перерисовывает именно этот маленький кусочек экрана, не дёргая всю таблицу целиком.

//Давайте заглянем под капот и разберём, как именно устроена эта внутренняя подписка движка MAUI — от момента запуска приложения до клика на ячейку.

//Шаг 1. Как MAUI подписывается «под капотом»
//Когда страница Varta_832 только создаётся, в конструкторе выполняется:

//C#
//LoopsCollectionView.ItemsSource = CurrentBlockLoops;
//В XAML у вас написано:

//XML
//<Label Grid.Column="5" Text="{Binding TypeCode}" ... />
//В этот момент графический движок MAUI для каждой из 8 строк делает следующую скрытую работу:

//Создаёт внутренний объект-наблюдатель(Binding Expression).

//Для ячейки TypeCode создаётся невидимый служебный мостик между свойством Label.Text и свойством LoopRowModel.TypeCode.

//Проверяет интерфейс:

//MAUI проверяет:

//«Реализует ли переданный мне объект строки интерфейс INotifyPropertyChanged?»

//Видит: да, реализует!

//Оформляет невидимую подписку:

//Движок MAUI буквально выполняет скрытый C#-код, аналогичный такому:

//C#
//// Внутренний код MAUI, который скрыт от наших глаз:
//row.PropertyChanged += OnBindingPropertyChanged;
//Всё! С этого момента движок MAUI «держит руку на пульсе» объекта row.

//Шаг 2. Что происходит при вызове OnPropertyChanged("TypeCode")
//Теперь переносимся в момент, когда из Bluetooth прилетели свежие данные:

//В цикле выполняется присвоение:

//C#
//row.TypeCode = frame.Values[i].Code; // например, пришла строка "03"
//Срабатывает сеттер внутри класса LoopRowModel:

//C#
//public string TypeCode
//{
//    get => _typeCode;
//    set
//    {
//        _typeCode = value;
//        OnPropertyChanged(); // Компилятор передал сюда "TypeCode"
//    }
//}
//Метод OnPropertyChanged делает вызов:

//C#
//PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("TypeCode"));
//Что делает тот самый скрытый внутренний метод MAUI(OnBindingPropertyChanged), который был подписан?

//Он получает оповещение: «У объекта this изменилось свойство с именем "TypeCode"!»

//Движок MAUI смотрит в свой список привязок:

//«Так, к свойству TypeCode у меня привязан Label в 5 - й колонке этой строки».

//Движок считывает новое значение через геттер: row.TypeCode(где уже лежит "03").

//И напрямую в графическом представлении присваивает:

//C#
//labelColumn5.Text = "03";
//Экран смартфона перерисовывает пару пикселей в этой конкретной ячейке.

//Главный вывод:
//Вам не нужно вручную писать код вроде myLabel.Text = row.TypeCode для каждой ячейки.

//Вся рутина переложена на движок MAUI:

//XAML через { Binding TypeCode}
//указывает, куда смотреть.

//Интерфейс INotifyPropertyChanged даёт MAUI колокольчик (событие), в который объект звонит при любом изменении.

//Как только колокольчик звенит с именем "TypeCode", MAUI сам находит нужный Label и перерисовывает его значение на экране.


public class LoopRowModel : INotifyPropertyChanged
{
    private string _typeText = "Пожежний 1";
    private string _typeCode = "03";
    private string _statusText = "НОРМА";
    private string _statusCode = "07";

    private string? _address = "null";

    private string _identifier = "null";
    private Color _rowBackgroundColor = Color.FromArgb("#C8E6C9");

    // Буфер для хранения текста типа шлейфа, который будет использоваться в EditTypesPopup
    private string _bufferTypeText = "null";

    private string _bufferTypeCode = "null";

    // # - для записи в EditTypesPopup, чтобы знать, что тип был изменен - и записи в приборе конфигуратора - для тип ШС
    private bool _isTypeModified;
    public bool IsTypeModified
    {
        get => _isTypeModified;
        set
        {
            _isTypeModified = value;
            OnPropertyChanged();
        }
    }


    // Буфер для хранения текста типа шлейфа, который будет использоваться в EditTypesPopup
    public string BufferTypeText
    {
        get => _bufferTypeText;
        set
        {
            _bufferTypeText = value;
           OnPropertyChanged();
        }
    }

    // Буфер для хранения кода типа шлейфа, который будет использоваться в EditTypesPopup
    public string BufferTypeCode
    {
        get => _bufferTypeCode;
        set
        {
            _bufferTypeCode = value;
            OnPropertyChanged();
        }
    }

    // EditTypesPopup
    public Entry? AssociatedEntry { get; set; }
    //


    // номер порядковый
    public int Number { get; set; }
    // адресс
    public string? Address
    {
        get { return _address; }

        set { _address = value; OnPropertyChanged(); }
    }

    // номер шлейфа
    public int LoopNumber { get; set; }
    //Ідентіфікатор
    public string Identifier 
    {
        get { return _identifier; }

        set { _identifier = value; OnPropertyChanged(); }
    }


    
    //Тип 
    public string TypeText
    {
        get => _typeText;
        set { _typeText = value; OnPropertyChanged(); }
    }
    //код типа
    public string TypeCode
    {
        get => _typeCode;
        set { _typeCode = value; OnPropertyChanged(); }
    }
    //Стан
    public string StatusText
    {
        get => _statusText;
        set
        {
            _statusText = value;
            OnPropertyChanged();  // Компилятор САМ превращает это в OnPropertyChanged("StatusText");
            UpdateRowColor();
        }
    }
    //код стана
    public string StatusCode
    {
        get => _statusCode;
        set { _statusCode = value; OnPropertyChanged(); }
    }

    public Color RowBackgroundColor
    {
        get => _rowBackgroundColor;
        set { _rowBackgroundColor = value; OnPropertyChanged(); }
    }



    private void UpdateRowColor()
    {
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

    // Подписчиком выступает движок привязки данных XAML (Binding Engine).
    public event PropertyChangedEventHandler PropertyChanged;

    //protected void OnPropertyChanged([CallerMemberName] string propName = null)
    //    => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));

    //Но здесь перед параметром стоит атрибут [CallerMemberName].
    //Этот атрибут даёт компилятору Visual Studio прямую команду:
    //Если вы вызвали OnPropertyChanged() например,внутри свойства StatusText:
    // то в момент компиляции строка превращается в OnPropertyChanged("StatusText");
    protected void OnPropertyChanged([CallerMemberName] string propName = null)
    {  PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName)); }  

}









public class VartaValue
{
    public string Name { get; set; }
    public string Value { get; set; }
    public string Code { get; set; }

    public string Adress { get; set; }

    public string Identifier { get; set; }


 //   public string BufferTypeText { get; set; }

    public string BufferTypeCode { get; set; }

}

public class VartaFrame
{
    public string Index { get; set; }
    public string SubIndex { get; set; }
    public bool Exists { get; set; }
    public string Adress { get; set; }

    public string Identifier { get; set; }

   // public string BufferTypeText { get; set; }
    public string BufferTypeCode { get; set; }


    // Создаем контейнер  для коллекции, Values - это коллекция (ObservableCollection<...>), список.
    public ObservableCollection<VartaValue> Values { get; set; } = new();
}





//Да, абсолютно верно!Вы точно связали вместе XAML-разметку и C#-код.

//Именно в этой точке они соединяются:

//Как эта связка работает в деталях:
//В коде C# вы задаёте источник данных:

//C#
//LoopsCollectionView.ItemsSource = CurrentBlockLoops;
//В CurrentBlockLoops лежат 8 экземпляров вашего класса LoopRowModel.

//CollectionView генерирует 8 строк по шаблону DataTemplate:
//Для каждого из 8 объектов LoopRowModel MAUI создаёт визуальный контейнер Grid с набором Label.
//При этом для каждого Grid его контекстом данных (BindingContext) становится конкретный экземпляр LoopRowModel.

//Скрытая подписка MAUI (Binding Engine):
//Когда движок привязки видит выражения вроде:

//BackgroundColor= "{Binding RowBackgroundColor}"

//Text= "{Binding StatusText}"

//Text= "{Binding TypeText}"

//он проверяет: реализует ли объект LoopRowModel интерфейс INotifyPropertyChanged?
//Видя, что да, реализует, MAUI «под капотом» автоматически делает подписку:

//C#
//row.PropertyChanged += (sender, args) => 
//{
//    // Служебный код MAUI: обновить нужный элемент на экране
//};
//Когда срабатывает ваш код:
//Когда вы меняете свойство в коде:

//C#
//row.StatusText = "ПОЖЕЖА";
//вызывается:

//C#
//OnPropertyChanged();
//// внутри которого: PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("StatusText"));
//MAUI слышит этот вызов события, видит имя свойства "StatusText" и адрес конкретной строки(this), после чего мгновенно обновляет текст ячейки на экране.





//Хто саме підписується на INotifyPropertyChanged?
//Саме двіжок прив'язки XAML (Binding Engine) під капотом підписується на подію PropertyChanged кожного окремого об'єкта LoopRowModel,
//коли цей об'єкт потрапляє на екран. Коли об'єкт «дзвонить у дзвіночок», движок одразу знає, який саме Label треба оновити.

//Що робить колекція(ObservableCollection)?
//Колекція не підписується на зміни всередині об'єктів. Її роль — бути «контейнером-передавачем».
//Вона каже елементу CollectionView: "Ось тобі 8 посилань на об'єкти в пам'яті, намалюй для них 8 рядків".















//Архитектурный механизм и последовательность действий
//Ниже описан пошаговый процесс работы приложения при приеме данных, их хранении и реактивном обновлении пользовательского интерфейса(UI) в.NET MAUI.

//1. Инициализация и подготовка данных в памяти
//Создание глобального кеша: При запуске приложения метод InitializeAllLoops() создает в памяти единый массив (_allLoops типа List<LoopRowModel>), содержащий все 152 шлейфа(по 8 шлейфов на каждый из 19 возможных блоков). Объекты инициализируются базовыми или пустыми значениями "null".

//Отображение текущего блока: Метод ShowBlock(int blockIndex) выбирает из глобального кеша срез ровно из 8 объектов для текущего блока и заносит их по ссылке в экранную коллекцию CurrentBlockLoops(тип ObservableCollection<LoopRowModel>).

//Связь с интерфейсом(Мост): В конструкторе страницы CollectionView.ItemsSource = CurrentBlockLoops связывает экранную таблицу (CollectionView) с коллекцией CurrentBlockLoops. Движок MAUI автоматически строит 8 строк на экране на основе этих объектов.

//2. Прием данных от Bluetooth-устройства
//Асинхронное чтение: Фоновый сервис принимает пакет от прибора через единственный Bluetooth-сокет.Эксклюзивный доступ к сокету во время отправки запросов гарантируется семафором SemaphoreSlim(1, 1).

//Событие приема кадра: Когда кадр(VartaFrame) полностью сформирован, срабатывает событие DataReceivedFrame.

//3. Потокобезопасное обновление данных
//Переход в главный поток UI: С помощью MainThread.BeginInvokeOnMainThread обработчик переносит выполнение в главный поток пользовательского интерфейса, чтобы безопасно менять графические свойства.

//Обновление глобального кеша: В методе UpdateDataFromFrame(VartaFrame frame) код находит нужный объект в глобальном хранилище (_allLoops) по индексу и обновляет его свойства (например, TypeText, TypeCode, Address, StatusText).

//4. Реактивное обновление экрана (Data Binding)
//Срабатывание сеттера и событие: Когда свойство объекта LoopRowModel изменяется (например, row.TypeCode = frame.Values[i].Code), срабатывает стандартный сеттер этого свойства.

//Вызов OnPropertyChanged(): Благодаря интерфейсу INotifyPropertyChanged и атрибуту[CallerMemberName], сеттер автоматически вызывает метод PropertyChanged?.Invoke(...), передавая имя изменившегося свойства.

//Движок привязки (Binding Engine): Визуальный движок XAML, который под капотом подписан на это событие через конструкции вроде { Binding TypeCode}, «слышит» этот сигнал.

//Точечная перерисовка: Движок MAUI считывает новое значение через геттер и обновляет текст исключительно в конкретной ячейке на экране, не перерисовывая всю таблицу целиком.


//[БУДІВЕЛЬНІ БЛОКИ АРХІТЕКТУРИ]
       
// 1. Глобальний кеш            2.Екранний міст             3. Модель рядка(Дані)      4. Візуальний UI(XAML)
//+-----------------------+     +-----------------------+    +-----------------------+   +-------------------+
//| _allLoops             |     | CurrentBlockLoops     |    | LoopRowModel          |   | CollectionView    |
//| (List<LoopRowModel>)  | --> | (ObservableCollection)| -> | (INotifyPropertyChanged)|   | (Таблиця на екрані)|
//| Всі 152 шлейфи в пам'яті    | Показує поточні 8 рядів    | Зберігає числа та тексти  |   | Відображає 8 рядків|
//+-----------------------+     +-----------------------+    +-----------------------+   +-------------------+
//                                                                       ^                         |
//                                                                       | (Слідкує за змінами)    | (Підписка через
//                                                                       +-------------------------+  {Binding TypeCode})