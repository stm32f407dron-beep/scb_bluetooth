namespace skb_home;

public partial class BVK8Page : ContentPage
{

    // Ссылка на сервис Bluetooth, который будет использоваться для взаимодействия с Bluetooth-устройствами.
    private readonly IBluetooth_service _bluetoothService;

   // private BKNPage? _bKNPage;

    private readonly Varta_832 _parentPage;
    private bool Page_OnStubTabClicked = false;


    public BVK8Page(IBluetooth_service bluetoothService, Varta_832 parentPage)
	{
        _bluetoothService = bluetoothService;
        _parentPage = parentPage;

        InitializeComponent();
	}


	private async void OnClearClicked(object sender, EventArgs e)
    {
        
    }

	private async void OnSaveClicked(object sender, EventArgs e) { }


	private void OnDeviceAddressChanged(object sender, EventArgs e) { }

    private async void OnTerminalToggled(object sender, EventArgs e) { }

	private async void OnClearTerminalClicked(object sender, EventArgs e)
    {
      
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
        if (sender is not Button b) return;

        switch (b.Text)
        {
            case "БВШ":
                if (Navigation.NavigationStack.Count > 1)
                    await Navigation.PopAsync();
                break;

            case "БКН":
                await _parentPage.NavigateToBknAsync();
                break;

            case "БВК-8":
                await _parentPage.NavigateToBvk8Async();
                break;


            
        }
    }


}