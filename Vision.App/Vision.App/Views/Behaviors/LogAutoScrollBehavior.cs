using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace Vision.App.Views.Behaviors;

/// <summary>
/// Attached property that auto-scrolls a ListBox to the last item whenever its
/// ItemsSource appends entries.
/// </summary>
public static class LogAutoScrollBehavior
{
    public static readonly DependencyProperty AutoScrollProperty =
        DependencyProperty.RegisterAttached(
            "AutoScroll",
            typeof(bool),
            typeof(LogAutoScrollBehavior),
            new PropertyMetadata(false, OnAutoScrollChanged));

    public static void SetAutoScroll(DependencyObject element, bool value)
        => element.SetValue(AutoScrollProperty, value);

    public static bool GetAutoScroll(DependencyObject element)
        => (bool)element.GetValue(AutoScrollProperty);

    // Per-ListBox handler so we can unhook the correct delegate.
    private static readonly Dictionary<ListBox, NotifyCollectionChangedEventHandler> Handlers = new();
    private static readonly Dictionary<ListBox, INotifyCollectionChanged>            Sources  = new();

    private static void OnAutoScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ListBox lb) return;

        if ((bool)e.NewValue)
        {
            lb.Loaded   -= OnLoaded;
            lb.Unloaded -= OnUnloaded;
            lb.Loaded   += OnLoaded;
            lb.Unloaded += OnUnloaded;
            if (lb.IsLoaded) Hook(lb);
        }
        else
        {
            Unhook(lb);
            lb.Loaded   -= OnLoaded;
            lb.Unloaded -= OnUnloaded;
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is ListBox lb) Hook(lb);
    }

    private static void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (sender is ListBox lb) Unhook(lb);
    }

    private static void Hook(ListBox lb)
    {
        Unhook(lb);
        if (lb.ItemsSource is INotifyCollectionChanged inc)
        {
            NotifyCollectionChangedEventHandler handler = (s, e) => ScrollToEnd(lb);
            inc.CollectionChanged += handler;
            Handlers[lb] = handler;
            Sources[lb]  = inc;
        }
        ScrollToEnd(lb);
    }

    private static void Unhook(ListBox lb)
    {
        if (Sources.TryGetValue(lb, out var src) && Handlers.TryGetValue(lb, out var h))
        {
            src.CollectionChanged -= h;
        }
        Sources.Remove(lb);
        Handlers.Remove(lb);
    }

    private static void ScrollToEnd(ListBox lb)
    {
        if (lb.Items.Count == 0) return;
        object last = lb.Items[lb.Items.Count - 1];
        lb.Dispatcher.BeginInvoke(new Action(() =>
        {
            try { lb.ScrollIntoView(last); } catch { }
        }));
    }
}
