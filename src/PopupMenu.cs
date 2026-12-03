using System.ComponentModel;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak;

internal static unsafe class PopupMenu
{
    public static TrayAction? Show(HWND owner, IReadOnlyList<MenuEntry> entries, int x, int y)
    {
        var menu = CreateMenu();
        try
        {
            List<TrayAction> actions = [];
            Fill(menu, entries, actions);

            PInvoke.SetForegroundWindow(owner);
            var flags = TRACK_POPUP_MENU_FLAGS.TPM_RETURNCMD | TRACK_POPUP_MENU_FLAGS.TPM_RIGHTBUTTON | TRACK_POPUP_MENU_FLAGS.TPM_BOTTOMALIGN;
            var chosenId = PInvoke.TrackPopupMenuEx(menu, (uint)flags, x, y, owner, null).Value;
            PInvoke.PostMessage(owner, PInvoke.WM_NULL, default, default);

            return chosenId > 0 ? actions[chosenId - 1] : null;
        }
        finally
        {
            PInvoke.DestroyMenu(menu);
        }
    }

    private static HMENU CreateMenu()
    {
        var menu = PInvoke.CreatePopupMenu();
        if (menu.IsNull)
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not create the tray menu.");

        return menu;
    }

    private static void Fill(HMENU menu, IReadOnlyList<MenuEntry> entries, List<TrayAction> actions)
    {
        foreach (var entry in entries)
        {
            switch (entry)
            {
                case MenuSeparator:
                    Append(menu, new MENUITEMINFOW { fMask = MENU_ITEM_MASK.MIIM_FTYPE, fType = MENU_ITEM_TYPE.MFT_SEPARATOR }, null);
                    break;
                case MenuSubmenu submenu:
                    var child = CreateMenu();
                    Append(menu, new MENUITEMINFOW
                    {
                        fMask = MENU_ITEM_MASK.MIIM_FTYPE | MENU_ITEM_MASK.MIIM_STRING | MENU_ITEM_MASK.MIIM_SUBMENU,
                        fType = MENU_ITEM_TYPE.MFT_STRING,
                        hSubMenu = child,
                    }, submenu.Text);
                    Fill(child, submenu.Entries, actions);
                    break;
                case MenuCommand command:
                    Append(menu, new MENUITEMINFOW
                    {
                        fMask = MENU_ITEM_MASK.MIIM_FTYPE | MENU_ITEM_MASK.MIIM_STATE | MENU_ITEM_MASK.MIIM_ID | MENU_ITEM_MASK.MIIM_STRING,
                        fType = command.Mark == MenuMark.Radio ? MENU_ITEM_TYPE.MFT_STRING | MENU_ITEM_TYPE.MFT_RADIOCHECK : MENU_ITEM_TYPE.MFT_STRING,
                        fState = StateOf(command),
                        wID = Register(command.Action, actions),
                    }, command.Text);
                    break;
            }
        }
    }

    private static MENU_ITEM_STATE StateOf(MenuCommand command)
    {
        MENU_ITEM_STATE state = 0;
        if (command.IsMarked)
            state |= MENU_ITEM_STATE.MFS_CHECKED;
        if (!command.Enabled)
            state |= MENU_ITEM_STATE.MFS_DISABLED;

        return state;
    }

    private static uint Register(TrayAction? action, List<TrayAction> actions)
    {
        if (action is null)
            return 0;

        actions.Add(action);
        return (uint)actions.Count;
    }

    private static void Append(HMENU menu, MENUITEMINFOW item, string? text)
    {
        item.cbSize = (uint)sizeof(MENUITEMINFOW);
        var position = (uint)PInvoke.GetMenuItemCount(menu);

        fixed (char* textPointer = text)
        {
            item.dwTypeData = new PWSTR(textPointer);
            if (!PInvoke.InsertMenuItem(menu, position, true, &item))
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not add a tray menu item.");
        }
    }
}
