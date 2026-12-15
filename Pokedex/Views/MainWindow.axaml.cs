using Avalonia.Controls;
using Avalonia.Input;
using Pokedex.ViewModels;

namespace Pokedex.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // The suggestions come from the view model's local index, so there's no request per keystroke
    private void OnPopulating(object? sender, PopulatingEventArgs e)
    {
        if (sender is AutoCompleteBox box && DataContext is MainViewModel vm) {
            box.ItemsSource = vm.Suggest(e.Parameter ?? "");
            box.PopulateComplete();
        }
    }

    private void OnSuggestionChosen(object? sender, SelectionChangedEventArgs e)
    {
        if (e.AddedItems.Count > 0 && e.AddedItems[0] is SearchSuggestion pick && DataContext is MainViewModel vm) {
            vm.SearchText = pick.Name;
            vm.SearchCommand.Execute(null);
        }
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is AutoCompleteBox box && DataContext is MainViewModel vm) {
            vm.SearchText = box.Text ?? "";
            vm.SearchCommand.Execute(null);
        }
    }
}
