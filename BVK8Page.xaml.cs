namespace skb_home;

public partial class BVK8Page : ContentPage
{
	public BVK8Page()
	{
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

	private async void OnStubTabClicked(object sender, EventArgs e)
    {       // Логіка для вкладки "Stub"



        try
        {

            if (sender is Button b)
            {

                if (b.Text == "БВШ") { await Navigation.PopAsync(); }




            }





        }
        catch (Exception)
        {

            throw;
        }
        finally
        {
            // Завершальні дії, якщо потрібно
        }
        

      
    }




}