using System.Collections.ObjectModel;

namespace skb_home;

public partial class IdentifierBKNPage : ContentPage
{

    private readonly IBluetooth_service? _bluetoothService;

    private  List<LoopRowModel_BKN>? _allLoops;


    public IdentifierBKNPage(IBluetooth_service? bluetoothService, List<LoopRowModel_BKN>? allLoops)
	{

		_bluetoothService = bluetoothService;
		_allLoops = allLoops;

		InitializeComponent();

		BuildRows();


    }


	private void BuildRows() 
	{
		Container15Loops.Clear();


       


		for (int i = 0; i < 15; i++)
		{

            if (_allLoops == null || _allLoops.Count < 15 * 8) return;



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
                Text = $"БКН {i + 1}:",
                VerticalTextAlignment = TextAlignment.Center,
                FontSize = 13,
                TextColor = Colors.Black,
                FontAttributes = FontAttributes.Bold

            };

            //вторая колонка: Entry для ввода текста индификатора ШС
            var entry = new Entry
            {
                Text = _allLoops?[i * 8].Identifier,
                Keyboard = Keyboard.Text,
                HorizontalTextAlignment = TextAlignment.Center,
                HeightRequest = 34,
                FontSize = 13
            };
            //делаем подписку на обновление
            entry.TextChanged += delegate (object? sender, TextChangedEventArgs text) 
            {


              // entry.Text = text.NewTextValue;
             //   _allLoops[i].Identifier = text.NewTextValue;  
            
            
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




    private async void OnCancelClicked(object sender,EventArgs args) { }


	private async void OnSaveClicked(object sender, EventArgs args) { }


}