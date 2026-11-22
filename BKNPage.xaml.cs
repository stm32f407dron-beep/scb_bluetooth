using System.Collections.ObjectModel;
using System.ComponentModel;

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


    public BKNPage(IBluetooth_service bluetoothService)
	{

        _bluetoothService = bluetoothService;
		InitializeComponent();

        //запуск приема -> Rx
        _bluetoothService.ReceiverData_Varta832();

        // главным источниом данных являеться эта страница
        // для <DataTemplate> - данных {Binding Number} и так далее 
        BindingContext = this; // где искать данные
        //берем контейнер LoopsCollectionView(хамл) и источником данных для него являеться коллекция - CurrentBlockLoops
        // тоесть подключение коллекции до визуального компонента CollectionView на екране

      //  LoopsCollectionView.ItemsSource = CurrentBlockLoops; // привязать таблицу хамл к коллекции с#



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
        BtnReadCurrent.Text = $"Зчитати поточний БКН {BKN_modul}";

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
        _bluetoothService.DataReceivedFrameBKN += OnDataReceivedFrameBKN;


    }

    // уход со страницы
    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        _bluetoothService.DataReceivedFrameBKN -= OnDataReceivedFrameBKN;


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


                    }
                    //аналогично только для Стан ШС, которые лежат в коллекции с 8 ячейки
                    int statusIdx = i + 8;

                    if (statusIdx < bkn.Values.Count) 
                    {

                        row.StatusText = bkn.Values[statusIdx].Value;
                        row.StatusCode = bkn.Values[statusIdx].Code;
                    
                    
                    }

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
                    Identifier = "null",
                    TypeText = "null",
                    TypeCode = "null",
                    StatusText = "null",
                    StatusCode = "null"

                });

                number++;

            }


        }

    
    }


    private void OnDeviceAddressChanged(object sender, EventArgs e) 
    {

        if (DeviceAddressPicker.SelectedIndex >= 0) { _currentDeviceAddress = DeviceAddressPicker.SelectedIndex + 1; }
    
    
    
    }










    // переход по блочному меню
    private async void OnStubTabClicked(object sender, EventArgs e) 
    {

        if (sender is Button b)
        {

            if (b.Text == "БВШ")
            {

                if (Navigation.NavigationStack.Count > 1) { await Navigation.PopAsync(); }
               


            }
            else if (b.Text == "BVK") { }
        
        
        
        
        
        
        }
    
    
    
    
    
    }

    private async void OnClearClicked(object sender, EventArgs e) { }

    private async void OnSaveClicked(object sender, EventArgs e) => await DisplayAlert("Збереження", "Функція у розробці", "OK");


   
    //private async void OnSelectBshClicked(object sender,EventArgs e) { }
    private async void OnReadCurrentBshClicked(object sender,EventArgs e)
    {

        await Task.Delay(180);
        _allLoops[4].StatusText = "null2";
     //   CurrentBlockLoops[4].StatusCode = _allLoops[4].StatusCode;


    }


    private async void OnRemoteEntryChanged(object sender, TextChangedEventArgs e)
    {
        if (int.TryParse(e.NewTextValue, out int bkn) && bkn >= 1 && bkn <= 15)
        {
            BKN_modul = bkn;
            BtnReadCurrent.Text = $"Зчитати поточний БКН {bkn}";
        }
        else if (!string.IsNullOrEmpty(e.NewTextValue))
        {
            await DisplayAlert("Помилка", "Введіть дійсний номер від 1 до 15", "OK");
        }
    }





    // Терминал
    private async void OnTerminalToggled(object sender, ToggledEventArgs e) { }

    private async void OnClearTerminalClicked(object sender,EventArgs args) { }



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

        if (StatusText == "null") { RowBackgroundColor = Color.FromArgb("#82E0AA"); }
         else if(StatusText == "null2") { RowBackgroundColor = Color.FromArgb("#2E8B57"); }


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


    public ObservableCollection<VartaValueBKN> Values { get; set; } = new();

}
