using System.Collections.ObjectModel;

namespace skb_home;

public partial class IdentifierBKNPage : ContentPage
{

    private readonly IBluetooth_service? _bluetoothService;

    private  List<LoopRowModel_BKN>? _allLoops;



    private readonly Dictionary<int, string> _initialValues = new();



    // Храним текущий выбранный сетевой адрес прибора (число от 1 до 15)
    private int _currentDeviceAddress = 1;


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





    public IdentifierBKNPage(IBluetooth_service? bluetoothService, List<LoopRowModel_BKN>? allLoops, int currentDeviceAddress)
	{

		_bluetoothService = bluetoothService;
		_allLoops = allLoops;
        _currentDeviceAddress = currentDeviceAddress;

		InitializeComponent();


        //перезапись
        for (int i = 0; i < 15; i++)
        {
            if (_allLoops != null && _allLoops.Count >= 15 * 8)
            {
                _initialValues[i] = _allLoops[i * 8].Identifier ?? "null";
            }
        }





        BuildRows();


    }


	private void BuildRows() 
	{
		Container15Loops.Clear();


       


		for (int i = 0; i < 15; i++)
		{

            if (_allLoops == null || _allLoops.Count < 15 * 8) return;

            int rowIndex = i;

            var grid = new Grid {

                ColumnSpacing = 8,
                VerticalOptions = LayoutOptions.Center // центрируем сетку по вертикале внутри родительского класса

            };
            // создаем каркас из двух столбцов превый с Ауто(подстраивающийся) второй займет все остальное
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            // первая колонка
            var label = new Label()
            {
                Text = $"БКН {rowIndex + 1}:",
                VerticalTextAlignment = TextAlignment.Center,
                FontSize = 13,
                TextColor = Colors.Black,
                FontAttributes = FontAttributes.Bold

            };

            //вторая колонка: Entry для ввода текста индификатора ШС
            var entry = new Entry
            {
                Text = _allLoops?[rowIndex * 8].Identifier,
                Keyboard = Keyboard.Text,
                HorizontalTextAlignment = TextAlignment.Center,
                HeightRequest = 34,
                FontSize = 13
            };


            //перезапись
          //  _initialValues[i] = _allLoops?[i * 8].Identifier ?? "null";



            //делаем подписку на обновление
            entry.TextChanged += delegate (object? sender, TextChangedEventArgs text) 
            {
                _initialValues[rowIndex] = string.IsNullOrEmpty(text.NewTextValue) ? "null" : text.NewTextValue;
             //   _initialValues[rowIndex] = text.NewTextValue ?? "null";
             
            };


            entry.Unfocused += delegate (object? sender, FocusEventArgs focus) {

                if (string.IsNullOrEmpty(entry.Text)) { entry.Text = "null"; }
            
            
            };




            // добавляем в сетку label  в 0 столбец и 0 строку 
            grid.Add(label, 0, 0);
            // добавляем в сетку entry  в 0 столбец и 0 строку 
            grid.Add(entry, 1, 0);
            //добавляеем сетку и данные в один ряд в контейнер StackLayout
            Container15Loops.Add(grid);


        }





    }




    private async void OnCancelClicked(object sender,EventArgs args) { await Navigation.PopModalAsync(); }


	private async void OnSaveClicked(object sender, EventArgs args)
    {

        try
        {

            for (int i = 0; i < 15; i++)
            {
               

                if (_initialValues[i] != _allLoops?[i * 8].Identifier) 
                {

                  //  await DisplayAlert("Команда", " записати Indef", "OK");

                    byte[] indx = new byte[BknIdentifierIndexes[i].Length / 2];
                    for (int a = 0; a < indx.Length; a++)
                    {
                        //конвертируем в 16 - hex(Substring - берет по 2 символа и потом их конвнртирует)
                        indx[a] = Convert.ToByte(BknIdentifierIndexes[i].Substring(a * 2, 2), 16);
                    }
                    await _bluetoothService?.TransmitterData_write(_initialValues[i], 0x02, (byte)_currentDeviceAddress,indx, 0x0B, true);
                 //   await DisplayAlert("фор", $"i={i}:{_initialValues[i]} и {_allLoops?[i * 8].Identifier}", "OK");
                    await Task.Delay(150); // Ждем 1 секунду перед закрытием страницы
                 //   await DisplayAlert("фор", $"i={i}:{_initialValues[i]} и {_allLoops?[i * 8].Identifier}", "OK");

                }

            }

        }
        catch (Exception)
        {

            await DisplayAlert("Помилка", "Не вдалося записати Indef", "OK");
        }



        await Navigation.PopModalAsync(); 
    
    }


}