// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using Moq;

namespace System.Windows.Forms.Tests;

#if NET11_0_OR_GREATER
public class KioskModeManagerTests
{
    [WinFormsFact]
    public void KioskModeManager_Ctor_Default()
    {
        using SubKioskModeManager manager = new();

        Assert.False(manager.AlwaysOn);
        Assert.Null(manager.Container);
        Assert.Null(manager.ContainerControl);
        Assert.False(manager.DesignMode);
        Assert.True(manager.EscapeExitsFullScreen);
        Assert.False(manager.FullScreen);
        Assert.Equal(0, manager.MousePointerAutoHideDelay);
        Assert.Null(manager.Site);
        Assert.Equal(Keys.F11, manager.ToggleFullScreenKeys);
        Assert.False(manager.TopMostInFullScreen);
    }

    [WinFormsFact]
    public void KioskModeManager_Ctor_IContainer()
    {
        using Container container = new();
        using KioskModeManager manager = new(container);

        Assert.Same(container, manager.Container);
        Assert.NotNull(manager.Site);
    }

    [WinFormsFact]
    public void KioskModeManager_Ctor_NullContainer_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>("container", () => new KioskModeManager(null));
    }

    [WinFormsFact]
    public void KioskModeManager_ContainerControl_Set_GetReturnsExpected()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };

        Assert.Same(form, manager.ContainerControl);

        manager.ContainerControl = form;
        Assert.Same(form, manager.ContainerControl);

        manager.ContainerControl = null;
        Assert.Null(manager.ContainerControl);
    }

    [WinFormsFact]
    public void KioskModeManager_ContainerControl_SetWithHandler_CallsContainerControlChanged()
    {
        using Form form = new();
        using KioskModeManager manager = new();
        int callCount = 0;
        EventHandler handler = (sender, e) =>
        {
            Assert.Same(manager, sender);
            Assert.Same(EventArgs.Empty, e);
            callCount++;
        };

        manager.ContainerControlChanged += handler;
        manager.ContainerControl = form;
        Assert.Equal(1, callCount);

        manager.ContainerControl = form;
        Assert.Equal(1, callCount);

        manager.ContainerControl = null;
        Assert.Equal(2, callCount);

        manager.ContainerControlChanged -= handler;
        manager.ContainerControl = form;
        Assert.Equal(2, callCount);
    }

    [WinFormsTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3000)]
    public void KioskModeManager_MousePointerAutoHideDelay_Set_GetReturnsExpected(int value)
    {
        using KioskModeManager manager = new()
        {
            MousePointerAutoHideDelay = value
        };

        Assert.Equal(value, manager.MousePointerAutoHideDelay);

        manager.MousePointerAutoHideDelay = value;
        Assert.Equal(value, manager.MousePointerAutoHideDelay);
    }

    [WinFormsFact]
    public void KioskModeManager_MousePointerAutoHideDelay_SetNegative_ThrowsArgumentOutOfRangeException()
    {
        using KioskModeManager manager = new();

        Assert.Throws<ArgumentOutOfRangeException>("value", () => manager.MousePointerAutoHideDelay = -1);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_WithMousePointerAutoHideDelay_StartsTimer()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            MousePointerAutoHideDelay = 3000,
            FullScreen = true
        };

        Timer timer = manager.TestAccessor.Dynamic._mousePointerAutoHideTimer;

        Assert.True(timer.Enabled);
        Assert.Equal(3000, timer.Interval);
    }

    [WinFormsFact]
    public void KioskModeManager_MousePointerAutoHideDelay_SetWhileFullScreen_UpdatesTimer()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            MousePointerAutoHideDelay = 1000,
            FullScreen = true
        };

        manager.MousePointerAutoHideDelay = 2500;
        Timer timer = manager.TestAccessor.Dynamic._mousePointerAutoHideTimer;

        Assert.True(timer.Enabled);
        Assert.Equal(2500, timer.Interval);
    }

    [WinFormsFact]
    public void KioskModeManager_MousePointerAutoHideDelay_SetZero_ShowsPointerAndStopsTimer()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            MousePointerAutoHideDelay = 1000,
            FullScreen = true
        };
        manager.TestAccessor.Dynamic.OnMousePointerAutoHideTimerTick(null, EventArgs.Empty);

        manager.MousePointerAutoHideDelay = 0;
        Timer timer = manager.TestAccessor.Dynamic._mousePointerAutoHideTimer;

        Assert.False(manager.TestAccessor.Dynamic._isCursorHidden);
        Assert.False(timer.Enabled);
    }

    [WinFormsTheory]
    [BoolData]
    public void KioskModeManager_MousePointerAutoHideTimerTick_WhenInactive_DoesNotHidePointer(
        bool fullScreen)
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            MousePointerAutoHideDelay = fullScreen ? 0 : 1000,
            FullScreen = fullScreen
        };

        manager.TestAccessor.Dynamic.OnMousePointerAutoHideTimerTick(null, EventArgs.Empty);

        Assert.False(manager.TestAccessor.Dynamic._isCursorHidden);
    }

    [WinFormsTheory]
    [InlineData(Keys.F11)]
    [InlineData(Keys.None)]
    [InlineData(Keys.Alt | Keys.Enter)]
    [InlineData(Keys.Control | Keys.Shift | Keys.F)]
    public void KioskModeManager_ToggleFullScreenKeys_Set_GetReturnsExpected(Keys value)
    {
        using KioskModeManager manager = new()
        {
            ToggleFullScreenKeys = value
        };

        Assert.Equal(value, manager.ToggleFullScreenKeys);

        manager.ToggleFullScreenKeys = value;
        Assert.Equal(value, manager.ToggleFullScreenKeys);
    }

    [WinFormsTheory]
    [BoolData]
    public void KioskModeManager_AlwaysOn_Set_GetReturnsExpected(bool value)
    {
        using KioskModeManager manager = new()
        {
            AlwaysOn = value
        };

        Assert.Equal(value, manager.AlwaysOn);

        manager.AlwaysOn = value;
        Assert.Equal(value, manager.AlwaysOn);

        manager.AlwaysOn = !value;
        Assert.Equal(!value, manager.AlwaysOn);
    }

    [WinFormsTheory]
    [InlineData(Keys.Alt | Keys.Enter)]
    [InlineData(Keys.Control | Keys.Shift | Keys.F)]
    public void KioskModeManager_ProcessKeyboardActivity_MatchingKeyCombination_TogglesFullScreen(Keys keys)
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            ToggleFullScreenKeys = keys
        };

        manager.TestAccessor.Dynamic.ProcessKeyboardActivity(keys, false);
        Assert.True(manager.FullScreen);

        manager.TestAccessor.Dynamic.ProcessKeyboardActivity(keys & Keys.KeyCode, false);
        Assert.True(manager.FullScreen);

        manager.TestAccessor.Dynamic.ProcessKeyboardActivity(keys, false);
        Assert.False(manager.FullScreen);
    }

    [WinFormsFact]
    public void KioskModeManager_ProcessKeyboardActivity_KeysNone_DoesNotToggleFullScreen()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            ToggleFullScreenKeys = Keys.None
        };

        manager.TestAccessor.Dynamic.ProcessKeyboardActivity(Keys.None, false);

        Assert.False(manager.FullScreen);
    }

    [WinFormsFact]
    public void KioskModeManager_ToggleFullScreen_Form_RestoresExpected()
    {
        using Form form = new()
        {
            Bounds = new Rectangle(10, 20, 300, 200),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            WindowState = FormWindowState.Normal,
            TopMost = false
        };

        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            TopMostInFullScreen = true
        };
        Rectangle screenBounds = Screen.FromRectangle(form.Bounds).Bounds;

        manager.ToggleFullScreen();

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
        Assert.True(form.TopMost);
        Assert.Equal(FormWindowState.Normal, form.WindowState);
        Assert.Equal(screenBounds, form.Bounds);

        manager.ToggleFullScreen();

        Assert.False(manager.FullScreen);
        Assert.Equal(FormBorderStyle.FixedDialog, form.FormBorderStyle);
        Assert.False(form.TopMost);
        Assert.Equal(FormWindowState.Normal, form.WindowState);
        Assert.Equal(new Rectangle(10, 20, 300, 200), form.Bounds);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_CoversCompleteScreenBounds()
    {
        using Form form = new()
        {
            Bounds = new Rectangle(10, 20, 300, 200)
        };
        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };
        Rectangle screenBounds = Screen.FromRectangle(form.Bounds).Bounds;

        manager.FullScreen = true;

        Assert.Equal(FormWindowState.Normal, form.WindowState);
        Assert.Equal(screenBounds, form.Bounds);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_TransitionsSuspendPainting()
    {
        using Form form = new()
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(10, 20, 300, 200)
        };
        int styleChanges = 0;
        int sizeChanges = 0;
        form.Show();
        form.StyleChanged += (_, _) =>
        {
            styleChanges++;
            Assert.True(form.TestAccessor.Dynamic.SuspendPaintingCount > 0);
        };
        form.SizeChanged += (_, _) =>
        {
            sizeChanges++;
            Assert.True(form.TestAccessor.Dynamic.SuspendPaintingCount > 0);
        };
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            FullScreen = true
        };

        manager.FullScreen = false;

        Assert.True(styleChanges >= 2);
        Assert.True(sizeChanges >= 2);
        Assert.Equal(0, form.TestAccessor.Dynamic.SuspendPaintingCount);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_MinimizedForm_UsesRestoreMonitor()
    {
        using Form form = new()
        {
            Bounds = new Rectangle(10, 20, 300, 200),
            StartPosition = FormStartPosition.Manual
        };
        form.Show();
        form.WindowState = FormWindowState.Minimized;
        Rectangle restoreBounds = form.RestoreBounds;
        Rectangle screenBounds = Screen.FromRectangle(
            restoreBounds).Bounds;
        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };

        manager.FullScreen = true;

        Assert.Equal(screenBounds, form.Bounds);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_RefreshBounds_ReappliesScreenBounds()
    {
        using Form form = new()
        {
            Bounds = new Rectangle(10, 20, 300, 200)
        };
        Rectangle screenBounds = Screen.FromRectangle(
            form.Bounds).Bounds;
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            FullScreen = true
        };
        form.Bounds = new Rectangle(
            screenBounds.X + 10,
            screenBounds.Y + 10,
            300,
            200);

        manager.TestAccessor.Dynamic.RefreshFullScreenBounds();

        Assert.Equal(screenBounds, form.Bounds);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_DpiChanged_ReappliesScreenBounds()
    {
        using Form form = new()
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(10, 20, 300, 200)
        };
        form.Show();
        Rectangle screenBounds = Screen.FromRectangle(form.Bounds).Bounds;
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            FullScreen = true
        };
        form.DpiChanged += (_, _) => form.Bounds = new Rectangle(100, 100, 500, 400);
        RECT suggestedRect = new(100, 100, 500, 400);
        WPARAM dpi = WPARAM.MAKEWPARAM(144, 144);

        PInvokeCore.SendMessage(form, PInvokeCore.WM_DPICHANGED, dpi, ref suggestedRect);
        Application.DoEvents();

        Assert.True(manager.FullScreen);
        Assert.Equal(FormWindowState.Normal, form.WindowState);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
        Assert.Equal(screenBounds, form.Bounds);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_StatusStripDropDown_RemainsAttached()
    {
        using Form form = new()
        {
            Bounds = new Rectangle(10, 20, 300, 200)
        };
        using StatusStrip statusStrip = new();
        using ToolStripDropDownButton dropDownButton = new("Options");
        dropDownButton.DropDownItems.Add("First");
        statusStrip.Items.Add(dropDownButton);
        form.Controls.Add(statusStrip);
        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };

        form.Show();
        manager.FullScreen = true;
        dropDownButton.ShowDropDown();

        Rectangle itemScreenBounds = statusStrip.RectangleToScreen(dropDownButton.Bounds);
        Assert.InRange(
            Math.Abs(dropDownButton.DropDown.Bounds.Bottom - itemScreenBounds.Top),
            0,
            1);
    }

    [WinFormsFact]
    public void KioskModeManager_ToggleFullScreen_UserControlContainer_UsesParentForm()
    {
        using Form form = new();
        using UserControl userControl = new();
        form.Controls.Add(userControl);
        using KioskModeManager manager = new()
        {
            ContainerControl = userControl
        };

        manager.ToggleFullScreen();

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_ToggleFullScreen_UserControlContainerParentedAfterSet_UsesParentForm()
    {
        using Form form = new();
        using UserControl userControl = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = userControl
        };

        form.Controls.Add(userControl);
        manager.ToggleFullScreen();

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_SetBeforeUserControlIsParented_EntersWhenParented()
    {
        using Form form = new();
        using UserControl userControl = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = userControl,
            FullScreen = true
        };

        form.Controls.Add(userControl);

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_UserControlReparented_TransfersToNewForm()
    {
        using Form firstForm = new()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog
        };
        using Form secondForm = new();
        using UserControl userControl = new();
        firstForm.Controls.Add(userControl);
        using KioskModeManager manager = new()
        {
            ContainerControl = userControl,
            FullScreen = true
        };

        secondForm.Controls.Add(userControl);

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.FixedDialog, firstForm.FormBorderStyle);
        Assert.Equal(FormBorderStyle.None, secondForm.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_AncestorReparented_TransfersToNewForm()
    {
        using Form firstForm = new()
        {
            FormBorderStyle = FormBorderStyle.FixedDialog
        };
        using Form secondForm = new();
        using Panel panel = new();
        using UserControl userControl = new();
        panel.Controls.Add(userControl);
        firstForm.Controls.Add(panel);
        using KioskModeManager manager = new()
        {
            ContainerControl = userControl,
            FullScreen = true
        };

        secondForm.Controls.Add(panel);

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.FixedDialog, firstForm.FormBorderStyle);
        Assert.Equal(FormBorderStyle.None, secondForm.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_SetBeforeAncestorIsParented_EntersWhenParented()
    {
        using Form form = new();
        using Panel panel = new();
        using UserControl userControl = new();
        panel.Controls.Add(userControl);
        using KioskModeManager manager = new()
        {
            ContainerControl = userControl,
            FullScreen = true
        };

        form.Controls.Add(panel);

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_ContainerControl_SetWhileFullScreen_RestoresPreviousForm()
    {
        using Form form = new()
        {
            Bounds = new Rectangle(10, 20, 300, 200),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            WindowState = FormWindowState.Normal
        };

        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };

        manager.ToggleFullScreen();
        Assert.True(manager.FullScreen);

        manager.ContainerControl = null;

        Assert.False(manager.FullScreen);
        Assert.Equal(FormBorderStyle.FixedDialog, form.FormBorderStyle);
        Assert.Equal(FormWindowState.Normal, form.WindowState);
        Assert.Equal(new Rectangle(10, 20, 300, 200), form.Bounds);
    }

    [WinFormsFact]
    public void KioskModeManager_ContainerControl_Set_DoesNotChangeFormKeyPreview()
    {
        using Form form = new()
        {
            KeyPreview = false
        };

        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };

        Assert.False(form.KeyPreview);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_SetTrueThenFalse_EntersAndExitsFullScreen()
    {
        using Form form = new()
        {
            Bounds = new Rectangle(10, 20, 300, 200),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            WindowState = FormWindowState.Normal
        };

        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };

        manager.FullScreen = true;

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);

        manager.FullScreen = false;

        Assert.False(manager.FullScreen);
        Assert.Equal(FormBorderStyle.FixedDialog, form.FormBorderStyle);
        Assert.Equal(FormWindowState.Normal, form.WindowState);
        Assert.Equal(new Rectangle(10, 20, 300, 200), form.Bounds);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_TopMostDisabled_OverridesAndRestoresFormTopMost()
    {
        using Form form = new()
        {
            TopMost = true
        };
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            TopMostInFullScreen = false
        };

        manager.FullScreen = true;

        Assert.False(form.TopMost);

        manager.FullScreen = false;

        Assert.True(form.TopMost);
    }

    [WinFormsFact]
    public void KioskModeManager_FullScreen_SetWithHandler_CallsFullScreenChanged()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };

        int callCount = 0;
        EventHandler handler = (sender, e) =>
        {
            Assert.Same(manager, sender);
            Assert.Same(EventArgs.Empty, e);
            callCount++;
        };

        manager.FullScreenChanged += handler;

        manager.FullScreen = true;
        Assert.Equal(1, callCount);

        manager.FullScreen = true;
        Assert.Equal(1, callCount);

        manager.FullScreen = false;
        Assert.Equal(2, callCount);

        manager.FullScreenChanged -= handler;
        manager.FullScreen = true;
        Assert.Equal(2, callCount);
    }

    [WinFormsTheory]
    [NewAndDefaultData<EventArgs>]
    public void KioskModeManager_OnContainerControlChanged_Invoke_CallsContainerControlChanged(EventArgs eventArgs)
    {
        using SubKioskModeManager manager = new();
        int callCount = 0;
        EventHandler handler = (sender, e) =>
        {
            Assert.Same(manager, sender);
            Assert.Same(eventArgs, e);
            callCount++;
        };

        manager.ContainerControlChanged += handler;
        manager.OnContainerControlChanged(eventArgs);
        Assert.Equal(1, callCount);

        manager.ContainerControlChanged -= handler;
        manager.OnContainerControlChanged(eventArgs);
        Assert.Equal(1, callCount);
    }

    [WinFormsTheory]
    [NewAndDefaultData<EventArgs>]
    public void KioskModeManager_OnFullScreenChanged_Invoke_CallsFullScreenChanged(EventArgs eventArgs)
    {
        using SubKioskModeManager manager = new();
        int callCount = 0;
        EventHandler handler = (sender, e) =>
        {
            Assert.Same(manager, sender);
            Assert.Same(eventArgs, e);
            callCount++;
        };

        manager.FullScreenChanged += handler;
        manager.OnFullScreenChanged(eventArgs);
        Assert.Equal(1, callCount);

        manager.FullScreenChanged -= handler;
        manager.OnFullScreenChanged(eventArgs);
        Assert.Equal(1, callCount);
    }

    [WinFormsFact]
    public void KioskModeManager_Site_Set_AssignsRootComponentAsContainerControl()
    {
        using Form form = new();
        Mock<IDesignerHost> host = new();
        host.Setup(h => h.RootComponent).Returns(form);

        Mock<ISite> site = new();
        site.Setup(s => s.GetService(typeof(IDesignerHost))).Returns(host.Object);

        using KioskModeManager manager = new();
        manager.Site = site.Object;

        Assert.Same(form, manager.ContainerControl);
    }

    [WinFormsFact]
    public void KioskModeManager_Site_Set_DoesNotOverwriteExplicitContainerControl()
    {
        using Form explicitForm = new();
        using Form rootForm = new();
        Mock<IDesignerHost> host = new();
        host.Setup(h => h.RootComponent).Returns(rootForm);

        Mock<ISite> site = new();
        site.Setup(s => s.GetService(typeof(IDesignerHost))).Returns(host.Object);

        using KioskModeManager manager = new()
        {
            ContainerControl = explicitForm
        };

        manager.Site = site.Object;

        Assert.Same(explicitForm, manager.ContainerControl);
    }

    [WinFormsFact]
    public void KioskModeManager_Site_SetWithExplicitNull_DoesNotAssignRootComponent()
    {
        using Form form = new();
        Mock<IDesignerHost> host = new();
        host.Setup(h => h.RootComponent).Returns(form);

        Mock<ISite> site = new();
        site.Setup(s => s.GetService(typeof(IDesignerHost))).Returns(host.Object);

        using KioskModeManager manager = new()
        {
            ContainerControl = null
        };

        manager.Site = site.Object;

        Assert.Null(manager.ContainerControl);
    }

    [WinFormsFact]
    public void KioskModeManager_Site_SetWithoutExplicitContainerControl_UpdatesResolvedRootComponent()
    {
        using Form firstForm = new();
        using Form secondForm = new();

        Mock<IDesignerHost> firstHost = new();
        firstHost.Setup(h => h.RootComponent).Returns(firstForm);
        Mock<IDesignerHost> secondHost = new();
        secondHost.Setup(h => h.RootComponent).Returns(secondForm);

        Mock<ISite> firstSite = new();
        firstSite.Setup(s => s.GetService(typeof(IDesignerHost))).Returns(firstHost.Object);
        Mock<ISite> secondSite = new();
        secondSite.Setup(s => s.GetService(typeof(IDesignerHost))).Returns(secondHost.Object);

        using KioskModeManager manager = new();
        manager.Site = firstSite.Object;
        Assert.Same(firstForm, manager.ContainerControl);

        manager.Site = secondSite.Object;
        Assert.Same(secondForm, manager.ContainerControl);
    }

    [WinFormsFact]
    public void KioskModeManager_BeginInit_FullScreenSet_DoesNotEnterUntilEndInit()
    {
        using Form form = new()
        {
            Bounds = new Rectangle(10, 20, 300, 200),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            WindowState = FormWindowState.Normal
        };

        using KioskModeManager manager = new();
        ISupportInitialize supportInitialize = manager;
        Rectangle screenBounds = Screen.FromRectangle(form.Bounds).Bounds;

        supportInitialize.BeginInit();
        manager.ContainerControl = form;
        manager.FullScreen = true;

        Assert.Equal(FormBorderStyle.FixedDialog, form.FormBorderStyle);
        Assert.Equal(FormWindowState.Normal, form.WindowState);

        supportInitialize.EndInit();

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
        Assert.Equal(FormWindowState.Normal, form.WindowState);
        Assert.Equal(screenBounds, form.Bounds);
    }

    [WinFormsFact]
    public void KioskModeManager_DisposeWhileFullScreen_RestoresExpected()
    {
        using Form form = new()
        {
            Bounds = new Rectangle(10, 20, 300, 200),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            WindowState = FormWindowState.Normal,
            TopMost = false
        };

        KioskModeManager manager = new()
        {
            ContainerControl = form,
            TopMostInFullScreen = true,
            FullScreen = true
        };
        manager.Dispose();

        Assert.Equal(FormBorderStyle.FixedDialog, form.FormBorderStyle);
        Assert.Equal(FormWindowState.Normal, form.WindowState);
        Assert.Equal(new Rectangle(10, 20, 300, 200), form.Bounds);
        Assert.False(form.TopMost);
    }

    [WinFormsTheory]
    [InlineData(FormWindowState.Normal, false)]
    [InlineData(FormWindowState.Normal, true)]
    [InlineData(FormWindowState.Maximized, true)]
    public void KioskModeManager_UserControlDisposed_RestoresSurvivingHost(FormWindowState windowState, bool fullScreen)
    {
        using Form form = new()
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(70, 80, 650, 430)
        };
        using UserControl control = new();
        form.Controls.Add(control);
        form.Show();
        form.WindowState = windowState;
        Rectangle originalBounds = form.Bounds;
        Rectangle originalRestoreBounds = form.RestoreBounds;
        using KioskModeManager manager = new()
        {
            ContainerControl = control,
            TopMostInFullScreen = true,
            FullScreen = fullScreen
        };

        control.Dispose();

        Assert.False(form.IsDisposed);
        Assert.Equal(FormBorderStyle.Sizable, form.FormBorderStyle);
        Assert.Equal(windowState, form.WindowState);
        Assert.Equal(originalBounds, form.Bounds);
        Assert.Equal(originalRestoreBounds, form.RestoreBounds);
        Assert.False(form.TopMost);
        Assert.False(manager.FullScreen);
        Assert.Null(manager.TestAccessor.Dynamic._targetForm);
        Assert.Null(manager.TestAccessor.Dynamic._messageFilter);
        Assert.Empty((List<Control>)manager.TestAccessor.Dynamic._parentChain);
    }

    [WinFormsTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void KioskModeManager_UserControlDisposedDuringTargetReplacement_PreservesReplacement(bool replacementFullScreen)
    {
        using Form original = new()
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(70, 80, 650, 430)
        };
        using Form replacement = new()
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(220, 180, 370, 260)
        };
        using UserControl control = new();
        original.Controls.Add(control);
        original.Show();
        replacement.Show();
        Rectangle originalBounds = original.Bounds;
        Rectangle replacementBounds = replacement.Bounds;
        using KioskModeManager manager = new() { ContainerControl = control, FullScreen = true };
        bool replaced = false;
        original.StyleChanged += (_, _) =>
        {
            if (!replaced && original.FormBorderStyle != FormBorderStyle.None)
            {
                replaced = true;
                manager.ContainerControl = replacement;
                manager.FullScreen = replacementFullScreen;
            }
        };

        control.Dispose();

        Assert.True(replaced);
        Assert.Equal(originalBounds, original.Bounds);
        Assert.Equal(FormBorderStyle.Sizable, original.FormBorderStyle);
        Assert.Same(replacement, manager.ContainerControl);
        Assert.Same(replacement, manager.TestAccessor.Dynamic._targetForm);
        Assert.NotNull(manager.TestAccessor.Dynamic._messageFilter);
        Assert.Equal(replacementFullScreen, manager.FullScreen);
        if (replacementFullScreen)
        {
            Assert.Equal(FormBorderStyle.None, replacement.FormBorderStyle);
            manager.FullScreen = false;
        }

        Assert.Equal(FormBorderStyle.Sizable, replacement.FormBorderStyle);
        Assert.Equal(replacementBounds, replacement.Bounds);
    }

    [WinFormsFact]
    public void KioskModeManager_UserControlDisposalStyleThrows_CanRetryRestoration()
    {
        using Form form = new()
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(70, 80, 650, 430)
        };
        using UserControl control = new();
        form.Controls.Add(control);
        form.Show();
        Rectangle originalBounds = form.Bounds;
        using KioskModeManager manager = new()
        {
            ContainerControl = control,
            TopMostInFullScreen = true,
            FullScreen = true
        };
        InvalidOperationException expected = new("The border restoration failed.");
        void OnStyleChanged(object sender, EventArgs e) => throw expected;
        form.StyleChanged += OnStyleChanged;

        Exception exception = Record.Exception(control.Dispose);
        form.StyleChanged -= OnStyleChanged;

        Assert.Same(expected, exception);
        Assert.Same(form, manager.TestAccessor.Dynamic._targetForm);
        manager.FullScreen = false;
        Assert.False(manager.FullScreen);
        Assert.Equal(FormBorderStyle.Sizable, form.FormBorderStyle);
        Assert.Equal(originalBounds, form.Bounds);
        Assert.False(form.TopMost);
    }

    [WinFormsFact]
    public void KioskModeManager_UserControlDisposalNotificationThrows_DetachesMonitoring()
    {
        using Form form = new();
        using UserControl control = new();
        form.Controls.Add(control);
        form.Show();
        using KioskModeManager manager = new() { ContainerControl = control, FullScreen = true };
        InvalidOperationException expected = new("The fullscreen notification failed.");
        manager.FullScreenChanged += (_, _) => throw expected;

        Exception exception = Record.Exception(control.Dispose);

        Assert.Same(expected, exception);
        Assert.False(manager.FullScreen);
        Assert.Equal(FormBorderStyle.Sizable, form.FormBorderStyle);
        Assert.Null(manager.TestAccessor.Dynamic._targetForm);
        Assert.Null(manager.TestAccessor.Dynamic._messageFilter);
        Assert.Empty((List<Control>)manager.TestAccessor.Dynamic._parentChain);
    }

    [WinFormsFact]
    public void KioskModeManager_UserControlDisposedDuringHostDisposal_DoesNotRestoreHost()
    {
        using Form form = new();
        using UserControl control = new();
        form.Controls.Add(control);
        form.Show();
        using KioskModeManager manager = new() { ContainerControl = control, FullScreen = true };
        bool disposingControl = false;
        bool disposedDuringHandleDestruction = false;
        int styleChanges = 0;
        form.StyleChanged += (_, _) => styleChanges += disposingControl ? 1 : 0;
        form.HandleDestroyed += (_, _) =>
        {
            if (form.Disposing)
            {
                disposingControl = true;
                control.Dispose();
                disposingControl = false;
                disposedDuringHandleDestruction = true;
            }
        };

        form.Dispose();

        Assert.True(disposedDuringHandleDestruction);
        Assert.Equal(0, styleChanges);
        Assert.False(manager.FullScreen);
        Assert.Null(manager.TestAccessor.Dynamic._targetForm);
        Assert.Null(manager.TestAccessor.Dynamic._messageFilter);
    }

    [WinFormsTheory]
    [InlineData(FormWindowState.Normal)]
    [InlineData(FormWindowState.Maximized)]
    public void KioskModeManager_CloseWhileFullScreen_RestoresStateBeforeClosing(FormWindowState windowState)
    {
        using Container components = new();
        using ComponentForm form = new(components)
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(100, 100, 800, 600),
            TopMost = true
        };
        form.Show();
        form.WindowState = windowState;
        Rectangle originalBounds = windowState == FormWindowState.Normal ? form.Bounds : form.RestoreBounds;
        Rectangle savedBounds = Rectangle.Empty;
        FormWindowState savedState = FormWindowState.Minimized;
        FormBorderStyle savedBorder = FormBorderStyle.None;
        bool savedTopMost = false;
        // Register before the component to verify that subscription order does not affect saved settings.
        form.FormClosing += (_, _) =>
        {
            savedBounds = form.WindowState == FormWindowState.Normal ? form.Bounds : form.RestoreBounds;
            savedState = form.WindowState;
            savedBorder = form.FormBorderStyle;
            savedTopMost = form.TopMost;
        };
        using KioskModeManager manager = new(components) { ContainerControl = form, FullScreen = true };

        form.Close();

        Assert.Equal(originalBounds, savedBounds);
        Assert.Equal(originalBounds, form.BoundsInClosingOverride);
        Assert.Equal(windowState, savedState);
        Assert.Equal(FormBorderStyle.Sizable, savedBorder);
        Assert.True(savedTopMost);
        Assert.True(form.IsDisposed);
        Assert.False(manager.FullScreen);
    }

    [WinFormsFact]
    public void KioskModeManager_CloseWhileFullScreen_DoesNotAccessReleasedResources()
    {
        using Container components = new();
        using Form form = new ComponentForm(components);
        using KioskModeManager manager = new(components) { ContainerControl = form };
        bool closed = false;
        int postCloseChanges = 0;
        form.FormClosed += (_, _) => closed = true;
        form.StyleChanged += (_, _) =>
        {
            if (closed)
            {
                throw new InvalidOperationException("The form's rendering resources have already been released.");
            }
        };
        form.SizeChanged += (_, _) => postCloseChanges += closed ? 1 : 0;
        form.Layout += (_, _) => postCloseChanges += closed ? 1 : 0;
        form.Show();
        manager.FullScreen = true;

        Exception exception;
        try
        {
            exception = Record.Exception(form.Close);
        }
        finally
        {
            closed = false;
        }

        Assert.Null(exception);
        Assert.Equal(0, postCloseChanges);
        Assert.True(form.IsDisposed);
    }

    [WinFormsFact]
    public void KioskModeManager_CloseCancelled_ReturnsToFullScreen()
    {
        using Form form = new();
        using KioskModeManager manager = new() { ContainerControl = form };
        form.Show();
        manager.FullScreen = true;
        Rectangle fullscreenBounds = form.Bounds;
        form.FormClosing += (_, e) => e.Cancel = true;

        form.Close();

        Assert.False(form.IsDisposed);
        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
        Assert.Equal(fullscreenBounds, form.Bounds);
        manager.FullScreen = false;
    }

    [WinFormsFact]
    public void KioskModeManager_ApplicationExitClosing_RestoresOriginalState()
    {
        using Form form = new() { Bounds = new Rectangle(100, 100, 800, 600) };
        Rectangle originalBounds = form.Bounds;
        Rectangle savedBounds = Rectangle.Empty;
        form.FormClosing += (_, _) => savedBounds = form.Bounds;
        using KioskModeManager manager = new() { ContainerControl = form, FullScreen = true };

        Assert.False(form.RaiseFormClosingOnAppExit());

        Assert.Equal(originalBounds, savedBounds);
        Assert.False(manager.FullScreen);
    }

    [WinFormsFact]
    public void KioskModeManager_OwnerCloseCancelled_ReturnsOwnedFormToFullScreen()
    {
        using Form owner = new();
        using Form form = new();
        using KioskModeManager manager = new() { ContainerControl = form };
        owner.Show();
        form.Show(owner);
        manager.FullScreen = true;
        owner.FormClosing += (_, e) => e.Cancel = true;

        owner.Close();

        Assert.False(form.IsDisposed);
        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
        manager.FullScreen = false;
    }

    [WinFormsFact]
    public void KioskModeManager_ApplicationExitCancelledByAnotherForm_ReturnsToFullScreen()
    {
        using Form blocker = new();
        using Form form = new();
        using KioskModeManager manager = new() { ContainerControl = form };
        blocker.Show();
        form.Show();
        manager.FullScreen = true;
        blocker.FormClosing += (_, e) => e.Cancel = true;
        CancelEventArgs exit = new();

        Application.Exit(exit);

        Assert.True(exit.Cancel);
        Assert.False(form.IsDisposed);
        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
        manager.FullScreen = false;
    }

    [WinFormsFact]
    public void KioskModeManager_CloseCancelledWithExplicitExit_DoesNotResumeFullScreen()
    {
        using Form form = new();
        using KioskModeManager manager = new() { ContainerControl = form };
        form.Show();
        manager.FullScreen = true;
        form.FormClosing += (_, e) =>
        {
            manager.FullScreen = false;
            e.Cancel = true;
        };

        form.Close();

        Assert.False(form.IsDisposed);
        Assert.False(manager.FullScreen);
        Assert.Equal(FormBorderStyle.Sizable, form.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_ReusedDialog_StillRespondsToFullScreenKey()
    {
        using Form dialog = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = dialog,
            MousePointerAutoHideDelay = 3000,
            TopMostInFullScreen = true
        };
        int shownCount = 0;
        bool toggledOnSecondShow = false;
        bool topMostOnSecondShow = false;
        bool pointerHidden = false;
        bool pointerShownOnMovement = false;
        bool exitedOnEscape = false;
        dialog.Shown += (_, _) =>
        {
            shownCount++;
            if (shownCount == 2)
            {
                Message keyDown = Message.Create(dialog.Handle, (int)PInvokeCore.WM_KEYDOWN, (nint)Keys.F11, 0);
                Application.FilterMessage(ref keyDown);
                toggledOnSecondShow = manager.FullScreen;
                topMostOnSecondShow = dialog.TopMost;
                manager.TestAccessor.Dynamic.OnMousePointerAutoHideTimerTick(null, EventArgs.Empty);
                pointerHidden = manager.TestAccessor.Dynamic._isCursorHidden;
                Message mouseMove = Message.Create(dialog.Handle, (int)PInvokeCore.WM_MOUSEMOVE, 0, 0);
                Application.FilterMessage(ref mouseMove);
                pointerShownOnMovement = !manager.TestAccessor.Dynamic._isCursorHidden;
                Message escape = Message.Create(dialog.Handle, (int)PInvokeCore.WM_KEYDOWN, (nint)Keys.Escape, 0);
                Application.FilterMessage(ref escape);
                exitedOnEscape = !manager.FullScreen && !dialog.TopMost;
                manager.FullScreen = false;
            }

            dialog.DialogResult = DialogResult.OK;
        };

        Assert.Equal(DialogResult.OK, dialog.ShowDialog());
        Assert.False(dialog.IsDisposed);
        Assert.False(dialog.IsHandleCreated);
        using Form unrelated = new();
        Message unrelatedKey = Message.Create(unrelated.Handle, (int)PInvokeCore.WM_KEYDOWN, (nint)Keys.F11, 0);
        Application.FilterMessage(ref unrelatedKey);
        Assert.False(dialog.IsHandleCreated);
        Assert.Equal(DialogResult.OK, dialog.ShowDialog());
        Assert.Equal(2, shownCount);
        Assert.True(toggledOnSecondShow);
        Assert.True(topMostOnSecondShow);
        Assert.True(pointerHidden);
        Assert.True(pointerShownOnMovement);
        Assert.True(exitedOnEscape);
    }

    [WinFormsTheory]
    [InlineData(FormWindowState.Normal)]
    [InlineData(FormWindowState.Maximized)]
    public void KioskModeManager_ReusedDialog_QueuedInputAndTimer_PreserveWindowState(FormWindowState windowState)
    {
        using Form dialog = new()
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(100, 100, 600, 400)
        };
        using KioskModeManager manager = new()
        {
            ContainerControl = dialog,
            MousePointerAutoHideDelay = 300,
            TopMostInFullScreen = true,
            AlwaysOn = true
        };
        HANDLE powerRequest = manager.TestAccessor.Dynamic._powerRequestHandle;
        Exception failure = null;
        Rectangle originalBounds = Rectangle.Empty;
        Rectangle originalRestoreBounds = Rectangle.Empty;
        int shownCount = 0;
        int closingCount = 0;
        bool restoredWhenClosing = true;
        dialog.FormClosing += (_, _) =>
        {
            closingCount++;
            restoredWhenClosing &= !manager.FullScreen
                && !dialog.TopMost
                && dialog.WindowState == windowState
                && dialog.Bounds == originalBounds
                && dialog.RestoreBounds == originalRestoreBounds;
        };
        dialog.Shown += async (_, _) =>
        {
            try
            {
                shownCount++;
                dialog.WindowState = windowState;
                await Task.Yield();
                originalBounds = dialog.Bounds;
                originalRestoreBounds = dialog.RestoreBounds;
                Assert.True(PInvokeCore.PostMessage(dialog, PInvokeCore.WM_KEYDOWN, (nuint)Keys.F11));
                await WaitForAsync(() => manager.FullScreen);
                Assert.True(dialog.TopMost);
                Assert.Equal(Screen.FromControl(dialog).Bounds, dialog.Bounds);
                await WaitForAsync(() => manager.TestAccessor.Dynamic._isCursorHidden);

                Assert.True(PInvokeCore.PostMessage(dialog, PInvokeCore.WM_MOUSEMOVE, lParam: PARAM.FromPoint(new Point(20, 20))));
                await WaitForAsync(() => !manager.TestAccessor.Dynamic._isCursorHidden);
                Assert.True(PInvokeCore.PostMessage(dialog, PInvokeCore.WM_KEYDOWN, (nuint)Keys.Escape));
                await WaitForAsync(() => !manager.FullScreen);
                Assert.False(dialog.TopMost);
                Assert.Equal(windowState, dialog.WindowState);
                Assert.Equal(originalBounds, dialog.Bounds);
                Assert.Equal(originalRestoreBounds, dialog.RestoreBounds);
                Assert.False(manager.TestAccessor.Dynamic._isCursorHidden);

                Assert.True(PInvokeCore.PostMessage(dialog, PInvokeCore.WM_KEYDOWN, (nuint)Keys.F11));
                await WaitForAsync(() => manager.FullScreen);
                Assert.True(PInvokeCore.PostMessage(dialog, PInvokeCore.WM_CLOSE));
            }
            catch (Exception exception)
            {
                failure = exception;
                dialog.DialogResult = DialogResult.Cancel;
            }
        };

        for (int i = 0; i < 2; i++)
        {
            Assert.Equal(DialogResult.Cancel, dialog.ShowDialog());
            Assert.Null(failure);
            Assert.False(dialog.IsDisposed);
            Assert.False(dialog.IsHandleCreated);
            Assert.True(restoredWhenClosing);
            Assert.False(manager.TestAccessor.Dynamic._isCursorHidden);
            Assert.Equal(powerRequest, (HANDLE)manager.TestAccessor.Dynamic._powerRequestHandle);
        }

        Assert.Equal(2, shownCount);
        Assert.Equal(2, closingCount);
        manager.Dispose();
        Assert.True(((HANDLE)manager.TestAccessor.Dynamic._powerRequestHandle).IsNull);

        static async Task WaitForAsync(Func<bool> condition)
        {
            for (int i = 0; i < 250 && !condition(); i++)
            {
                await Task.Delay(20);
            }

            Assert.True(condition(), "The queued input or real cursor timer did not produce the expected state.");
        }
    }

    [WinFormsFact]
    public void KioskModeManager_OwnerCloseException_RestoresPreviouslyProcessedOwnedForms()
    {
        using Form owner = new();
        using Form first = new() { Owner = owner };
        using Form second = new() { Owner = owner };
        using KioskModeManager firstManager = new() { ContainerControl = first, FullScreen = true };
        using KioskModeManager secondManager = new() { ContainerControl = second, FullScreen = true };
        int closingCount = 0;
        Form earlier = null;
        first.FormClosing += OnChildClosing;
        second.FormClosing += OnChildClosing;

        void OnChildClosing(object sender, FormClosingEventArgs e)
        {
            if (++closingCount == 1)
            {
                earlier = (Form)sender!;
            }
            else
            {
                throw new InvalidOperationException("The later child could not close.");
            }
        }

        Message close = Message.Create(owner.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);
        Assert.Throws<InvalidOperationException>(() => owner.TestAccessor.Dynamic.WmClose(ref close));

        Assert.Equal(2, closingCount);
        Assert.False(owner.IsDisposed);
        Assert.NotNull(earlier);
        Assert.Equal(FormBorderStyle.None, earlier.FormBorderStyle);
        Assert.True(earlier == first ? firstManager.FullScreen : secondManager.FullScreen);
    }

    [WinFormsTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void KioskModeManager_CloseAbortedAfterOwnerChanged_RestoresPreparedForm(
        bool applicationExit,
        bool throwOnClosing)
    {
        using Form owner = new();
        using Form child = new() { Owner = owner };
        using KioskModeManager manager = new() { ContainerControl = child, FullScreen = true };
        InvalidOperationException closingException = new("Closing failed.");
        owner.FormClosing += (_, e) =>
        {
            child.Owner = null;
            if (throwOnClosing)
            {
                throw closingException;
            }

            e.Cancel = true;
        };
        Message close = Message.Create(owner.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        Exception exception = Record.Exception(() =>
        {
            if (applicationExit)
            {
                Assert.True(owner.RaiseFormClosingOnAppExit());
            }
            else
            {
                owner.TestAccessor.Dynamic.WmClose(ref close);
            }
        });

        Assert.Same(throwOnClosing ? closingException : null, exception);
        Assert.Null(child.Owner);
        Assert.False(child.IsDisposed);
        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, child.FormBorderStyle);
    }

    [WinFormsTheory]
    [InlineData(false, false, 0)]
    [InlineData(false, true, 0)]
    [InlineData(true, false, 0)]
    [InlineData(true, true, 0)]
    [InlineData(false, false, 1)]
    [InlineData(false, true, 1)]
    [InlineData(true, false, 1)]
    [InlineData(true, true, 1)]
    [InlineData(false, false, 2)]
    [InlineData(false, true, 2)]
    [InlineData(true, false, 2)]
    [InlineData(true, true, 2)]
    public void KioskModeManager_RollbackHandlerThrows_RestoresOtherFormsAndPreservesException(
        bool applicationExit,
        bool throwOnClosing,
        int exceptionKind)
    {
        using Form owner = new();
        using Form first = new() { Owner = owner };
        using Form second = new() { Owner = owner };
        using KioskModeManager firstManager = new() { ContainerControl = first, FullScreen = true };
        using KioskModeManager secondManager = new() { ContainerControl = second, FullScreen = true };
        InvalidOperationException closingException = new("Closing failed.");
#pragma warning disable CA2201 // Simulate runtime exceptions raised by application callbacks during rollback.
        Exception rollbackException = exceptionKind switch
        {
            1 => new NullReferenceException("Rollback notification failed."),
            2 => new IndexOutOfRangeException("Rollback notification failed."),
            _ => new InvalidOperationException("Rollback notification failed.")
        };
#pragma warning restore CA2201
        int restoredCount = 0;
        firstManager.FullScreenChanged += OnFullScreenChanged;
        secondManager.FullScreenChanged += OnFullScreenChanged;

        void OnFullScreenChanged(object sender, EventArgs e)
        {
            if (((KioskModeManager)sender).FullScreen && ++restoredCount == 1)
            {
                throw rollbackException;
            }
        }

        owner.FormClosing += (_, e) =>
        {
            if (throwOnClosing)
            {
                throw closingException;
            }

            e.Cancel = true;
        };
        Message close = Message.Create(owner.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        Exception exception = Record.Exception(() =>
        {
            if (applicationExit)
            {
                owner.RaiseFormClosingOnAppExit();
            }
            else
            {
                owner.TestAccessor.Dynamic.WmClose(ref close);
            }
        });

        Assert.Same(throwOnClosing ? closingException : rollbackException, exception);
        Assert.Equal(2, restoredCount);
        Assert.True(firstManager.FullScreen);
        Assert.True(secondManager.FullScreen);
        Assert.False(owner.IsDisposed);
    }

    [WinFormsTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void KioskModeManager_ApplicationExitRollbackHandlerThrows_RestoresOtherForms(
        bool throwOnClosing,
        bool nullReference)
    {
        using Form owner = new();
        using Form first = new();
        using Form second = new();
        owner.Show();
        first.Show(owner);
        second.Show(owner);
        using KioskModeManager firstManager = new() { ContainerControl = first, FullScreen = true };
        using KioskModeManager secondManager = new() { ContainerControl = second, FullScreen = true };
        InvalidOperationException closingException = new("Closing failed.");
#pragma warning disable CA2201 // Simulate runtime exceptions raised by application callbacks during rollback.
        Exception rollbackException = nullReference
            ? new NullReferenceException("Rollback notification failed.")
            : new InvalidOperationException("Rollback notification failed.");
#pragma warning restore CA2201
        int restoredCount = 0;
        firstManager.FullScreenChanged += OnFullScreenChanged;
        secondManager.FullScreenChanged += OnFullScreenChanged;

        void OnFullScreenChanged(object sender, EventArgs e)
        {
            if (((KioskModeManager)sender).FullScreen && ++restoredCount == 1)
            {
                throw rollbackException;
            }
        }

        owner.FormClosing += (_, e) =>
        {
            if (throwOnClosing)
            {
                throw closingException;
            }

            e.Cancel = true;
        };

        Exception exception = Record.Exception(() => Application.Exit(new CancelEventArgs()));

        Assert.Same(throwOnClosing ? closingException : rollbackException, exception);
        Assert.Equal(2, restoredCount);
        Assert.True(firstManager.FullScreen);
        Assert.True(secondManager.FullScreen);
        Assert.False(owner.IsDisposed);
    }

    [WinFormsTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void KioskModeManager_MdiCloseAbortedAfterParentChanged_RestoresPreparedForm(bool throwOnClosing)
    {
        using Form parent = new() { IsMdiContainer = true };
        using Form child = new() { MdiParent = parent };
        parent.Show();
        child.Show();
        using KioskModeManager manager = new() { ContainerControl = child, FullScreen = true };
        InvalidOperationException closingException = new("Closing failed.");
        parent.FormClosing += (_, e) =>
        {
            child.MdiParent = null;
            if (throwOnClosing)
            {
                throw closingException;
            }

            e.Cancel = true;
        };
        Message close = Message.Create(parent.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        Exception exception = Record.Exception(() => parent.TestAccessor.Dynamic.WmClose(ref close));

        Assert.Same(throwOnClosing ? closingException : null, exception);
        Assert.Null(child.MdiParent);
        Assert.True(manager.FullScreen);
        Assert.False(child.IsDisposed);
    }

    [WinFormsFact]
    public void KioskModeManager_EndSessionCancelledAfterOwnerChanged_RestoresPreparedForm()
    {
        using Form owner = new();
        using Form child = new() { Owner = owner };
        using KioskModeManager manager = new() { ContainerControl = child, FullScreen = true };
        Message query = Message.Create(owner.Handle, (int)PInvokeCore.WM_QUERYENDSESSION, 0, 0);
        owner.TestAccessor.Dynamic.WmClose(ref query);
        Assert.False(manager.FullScreen);
        child.Owner = null;
        Message endSession = Message.Create(owner.Handle, (int)PInvokeCore.WM_ENDSESSION, 0, 0);

        owner.TestAccessor.Dynamic.WmClose(ref endSession);

        Assert.True(manager.FullScreen);
        Assert.False(child.IsDisposed);
    }

    [WinFormsTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void KioskModeManager_AlwaysOn_TargetCloses_RequestLastsUntilComponentDisposal(bool modal)
    {
        using Form form = new();
        using KioskModeManager manager = new() { ContainerControl = form, AlwaysOn = true };
        HANDLE request = manager.TestAccessor.Dynamic._powerRequestHandle;
        Assert.False(request.IsNull);
        if (modal)
        {
            form.Shown += (_, _) => form.DialogResult = DialogResult.OK;
            Assert.Equal(DialogResult.OK, form.ShowDialog());
        }
        else
        {
            form.Dispose();
        }

        HANDLE requestAfterClose = manager.TestAccessor.Dynamic._powerRequestHandle;
        Assert.Equal(request, requestAfterClose);

        manager.Dispose();

        HANDLE requestAfterDisposal = manager.TestAccessor.Dynamic._powerRequestHandle;
        Assert.True(requestAfterDisposal.IsNull);
    }

    [WinFormsFact]
    public void KioskModeManager_ModalEndSessionCancelled_ReturnsToFullScreen()
    {
        using Form dialog = new();
        using KioskModeManager manager = new() { ContainerControl = dialog };
        bool restoredBeforeClosing = false;
        bool resumedAfterCancellation = false;
        bool reachedNextIteration = false;
        using Timer timer = new() { Interval = 100 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            reachedNextIteration = true;
            dialog.DialogResult = DialogResult.OK;
        };
        dialog.Shown += (_, _) =>
        {
            manager.FullScreen = true;
            Message query = Message.Create(dialog.Handle, (int)PInvokeCore.WM_QUERYENDSESSION, 0, 0);
            dialog.TestAccessor.Dynamic.WmClose(ref query);
            restoredBeforeClosing = !manager.FullScreen;
            Message endSession = Message.Create(dialog.Handle, (int)PInvokeCore.WM_ENDSESSION, 0, 0);
            dialog.TestAccessor.Dynamic.WmClose(ref endSession);
            resumedAfterCancellation = manager.FullScreen;
            timer.Start();
        };

        Assert.Equal(DialogResult.OK, dialog.ShowDialog());

        Assert.True(restoredBeforeClosing);
        Assert.True(resumedAfterCancellation);
        Assert.True(reachedNextIteration);
    }

    [WinFormsTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void KioskModeManager_StaleTargetCallback_DoesNotDetachReplacement(bool disposing)
    {
        using Form original = new();
        using Form replacement = new();
        using KioskModeManager manager = new();
        if (disposing)
        {
            original.Disposed += MoveToReplacement;
        }
        else
        {
            original.FormClosed += MoveToReplacement;
        }

        void MoveToReplacement(object sender, EventArgs e)
        {
            manager.ContainerControl = replacement;
            manager.FullScreen = true;
        }

        manager.ContainerControl = original;
        if (disposing)
        {
            original.Dispose();
        }
        else
        {
            original.TestAccessor.Dynamic.OnFormClosed(new FormClosedEventArgs(CloseReason.UserClosing));
        }

        Assert.True(manager.FullScreen);
        Assert.Same(replacement, (Form)manager.TestAccessor.Dynamic._targetForm);
        Message key = Message.Create(replacement.Handle, (int)PInvokeCore.WM_KEYDOWN, (nint)Keys.F11, 0);
        Application.FilterMessage(ref key);
        Assert.False(manager.FullScreen);
        key = Message.Create(replacement.Handle, (int)PInvokeCore.WM_KEYDOWN, (nint)Keys.F11, 0);
        Application.FilterMessage(ref key);
        Assert.True(manager.FullScreen);
    }

    [WinFormsFact]
    public void KioskModeManager_StaleClosingCallback_DoesNotChangeReplacementFullScreen()
    {
        using Form original = new();
        using Form replacement = new();
        using KioskModeManager manager = new();
        original.FormClosingStarted += (_, _) =>
        {
            manager.ContainerControl = replacement;
            manager.FullScreen = true;
        };
        original.FormClosing += (_, e) => e.Cancel = true;
        manager.ContainerControl = original;
        Message close = Message.Create(original.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        original.TestAccessor.Dynamic.WmClose(ref close);

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, replacement.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_DisposalNotificationChangesTarget_PreservesReplacement()
    {
        using Form original = new();
        using Form replacement = new();
        using KioskModeManager manager = new() { ContainerControl = original, FullScreen = true };
        manager.FullScreenChanged += (_, _) =>
        {
            if (!manager.FullScreen)
            {
                manager.ContainerControl = replacement;
            }
        };

        original.Dispose();
        Message key = Message.Create(replacement.Handle, (int)PInvokeCore.WM_KEYDOWN, (nint)Keys.F11, 0);
        Application.FilterMessage(ref key);

        Assert.True(manager.FullScreen);
    }

    [WinFormsFact]
    public void KioskModeManager_RollbackHandlerThrows_RestartsMousePointerTimer()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            MousePointerAutoHideDelay = 3000,
            FullScreen = true
        };
        InvalidOperationException closingException = new("Closing failed.");
        form.FormClosing += (_, _) => throw closingException;
        manager.FullScreenChanged += (_, _) =>
        {
            if (manager.FullScreen)
            {
                throw new InvalidOperationException("Rollback notification failed.");
            }
        };
        Message close = Message.Create(form.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        Exception exception = Record.Exception(() => form.TestAccessor.Dynamic.WmClose(ref close));

        Assert.Same(closingException, exception);
        Assert.True(manager.FullScreen);
        Timer timer = manager.TestAccessor.Dynamic._mousePointerAutoHideTimer;
        Assert.True(timer.Enabled);
    }

    [WinFormsFact]
    public void KioskModeManager_TargetChangedDuringClosing_DoesNotResumeOnNewTarget()
    {
        using Form original = new();
        using Form replacement = new();
        using KioskModeManager manager = new() { ContainerControl = original, FullScreen = true };
        original.FormClosing += (_, e) =>
        {
            manager.ContainerControl = replacement;
            e.Cancel = true;
        };
        replacement.FormClosing += (_, e) => e.Cancel = true;
        Message originalClose = Message.Create(original.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);
        original.TestAccessor.Dynamic.WmClose(ref originalClose);
        Assert.False(manager.FullScreen);
        Message replacementClose = Message.Create(replacement.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        replacement.TestAccessor.Dynamic.WmClose(ref replacementClose);

        Assert.False(manager.FullScreen);
        Assert.Equal(FormBorderStyle.Sizable, replacement.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_TargetDisposedWhenNotificationThrows_DetachesMonitoring()
    {
        using Form form = new();
        using KioskModeManager manager = new() { ContainerControl = form, FullScreen = true };
        InvalidOperationException notificationException = new("Fullscreen notification failed.");
        manager.FullScreenChanged += (_, _) => throw notificationException;

        Exception exception = Record.Exception(form.Dispose);

        Assert.Same(notificationException, exception);
        Assert.Null(manager.TestAccessor.Dynamic._messageFilter);
        Assert.Null(manager.TestAccessor.Dynamic._targetForm);
    }

    [WinFormsFact]
    public void KioskModeManager_ClosePreparationTargetCleared_DoesNotThrow()
    {
        using Form original = new() { Bounds = new Rectangle(70, 80, 650, 430) };
        original.Show();
        Rectangle originalBounds = original.Bounds;
        using KioskModeManager manager = new() { ContainerControl = original, FullScreen = true };
        bool changed = false;
        original.StyleChanged += (_, _) =>
        {
            if (!changed && original.FormBorderStyle != FormBorderStyle.None)
            {
                changed = true;
                manager.ContainerControl = null;
            }
        };
        original.FormClosing += (_, e) => e.Cancel = true;
        Message close = Message.Create(original.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        Exception exception = Record.Exception(() => original.TestAccessor.Dynamic.WmClose(ref close));

        Assert.Null(exception);
        Assert.True(changed);
        Assert.Null(manager.ContainerControl);
        Assert.False(manager.FullScreen);
        Assert.Equal(originalBounds, original.Bounds);
    }

    [WinFormsTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void KioskModeManager_ClosePreparationTargetReplaced_PreservesReplacement(bool replacementFullScreen)
    {
        using Form original = new() { Bounds = new Rectangle(70, 80, 650, 430) };
        using Form replacement = new()
        {
            Bounds = new Rectangle(220, 180, 370, 260),
            FormBorderStyle = FormBorderStyle.FixedSingle,
            TopMost = true
        };
        original.Show();
        replacement.Show();
        Rectangle originalBounds = original.Bounds;
        Rectangle replacementBounds = replacement.Bounds;
        using KioskModeManager manager = new() { ContainerControl = original, FullScreen = true };
        bool changed = false;
        original.StyleChanged += (_, _) =>
        {
            if (!changed && original.FormBorderStyle != FormBorderStyle.None)
            {
                changed = true;
                manager.ContainerControl = replacement;
                manager.FullScreen = replacementFullScreen;
            }
        };
        original.FormClosing += (_, e) => e.Cancel = true;
        Message close = Message.Create(original.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        original.TestAccessor.Dynamic.WmClose(ref close);

        Assert.True(changed);
        Assert.Equal(originalBounds, original.Bounds);
        Assert.Same(replacement, manager.ContainerControl);
        Assert.Equal(replacementFullScreen, manager.FullScreen);
        Assert.Equal(
            replacementFullScreen ? FormBorderStyle.None : FormBorderStyle.FixedSingle,
            replacement.FormBorderStyle);
        if (replacementFullScreen)
        {
            Assert.Equal(Screen.FromControl(replacement).Bounds, replacement.Bounds);
            manager.FullScreen = false;
        }

        Assert.True(replacement.TopMost);
        Assert.Equal(replacementBounds, replacement.Bounds);
    }

    [WinFormsTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void KioskModeManager_NestedCloseAborted_PreservesOuterClosingGeometry(bool cancelOuter, bool throwInner)
    {
        using Form form = new() { Bounds = new Rectangle(90, 100, 640, 410) };
        form.Show();
        Rectangle normalBounds = form.Bounds;
        using KioskModeManager manager = new() { ContainerControl = form, FullScreen = true };
        bool inner = false;
        int closingCount = 0;
        Rectangle savedBounds = Rectangle.Empty;
        bool fullScreenInOuterHandler = true;
        InvalidOperationException expected = new("The nested close failed.");
        Exception innerException = null;
        form.FormClosing += (_, e) =>
        {
            closingCount++;
            if (inner)
            {
                if (throwInner)
                {
                    throw expected;
                }

                e.Cancel = true;
                return;
            }

            inner = true;
            try
            {
                Message nestedClose = Message.Create(form.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);
                innerException = Record.Exception(() => form.TestAccessor.Dynamic.WmClose(ref nestedClose));
            }
            finally
            {
                inner = false;
            }
        };
        form.FormClosing += (_, e) =>
        {
            if (!inner)
            {
                savedBounds = form.Bounds;
                fullScreenInOuterHandler = manager.FullScreen;
                e.Cancel = cancelOuter;
            }
        };
        Message close = Message.Create(form.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        form.TestAccessor.Dynamic.WmClose(ref close);

        Assert.Same(throwInner ? expected : null, innerException);
        Assert.Equal(2, closingCount);
        Assert.False(fullScreenInOuterHandler);
        Assert.Equal(normalBounds, savedBounds);
        Assert.Equal(cancelOuter, manager.FullScreen);
        Assert.Equal(!cancelOuter, form.IsDisposed);
    }

    [WinFormsTheory]
    [InlineData(FormWindowState.Normal, false)]
    [InlineData(FormWindowState.Maximized, false)]
    [InlineData(FormWindowState.Normal, true)]
    [InlineData(FormWindowState.Maximized, true)]
    public void KioskModeManager_ClosePreparationStyleThrows_RepairsPartialState(FormWindowState windowState, bool throwOnRollback)
    {
        using Form form = new()
        {
            StartPosition = FormStartPosition.Manual,
            Bounds = new Rectangle(120, 110, 620, 420),
            WindowState = windowState
        };
        form.Show();
        Rectangle originalBounds = form.Bounds;
        Rectangle originalRestoreBounds = form.RestoreBounds;
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            MousePointerAutoHideDelay = 10000,
            TopMostInFullScreen = true,
            FullScreen = true
        };
        Rectangle fullscreenBounds = form.Bounds;
        InvalidOperationException expected = new("Restoring the border failed.");
        bool thrown = false;
        void OnStyleChanged(object sender, EventArgs e)
        {
            if (throwOnRollback || (!thrown && form.FormBorderStyle != FormBorderStyle.None))
            {
                thrown = true;
                throw expected;
            }
        }

        form.StyleChanged += OnStyleChanged;
        Message close = Message.Create(form.Handle, (int)PInvokeCore.WM_CLOSE, 0, 0);

        Exception exception = Record.Exception(() => form.TestAccessor.Dynamic.WmClose(ref close));
        form.StyleChanged -= OnStyleChanged;

        Assert.Same(expected, exception);
        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
        Assert.Equal(fullscreenBounds, form.Bounds);
        Assert.True(form.TopMost);
        Timer timer = manager.TestAccessor.Dynamic._mousePointerAutoHideTimer;
        Assert.True(timer.Enabled);
        manager.FullScreen = false;
        Assert.Equal(windowState, form.WindowState);
        Assert.Equal(originalBounds, form.Bounds);
        Assert.Equal(originalRestoreBounds, form.RestoreBounds);
        Assert.False(form.TopMost);
    }

    [WinFormsTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task KioskModeManager_ClosedUserControlRehosted_StillHandlesInput(bool moveAfterManager, bool fullScreen)
    {
        using Form original = new();
        using Form replacement = new();
        using UserControl control = new() { Dock = DockStyle.Fill };
        original.Controls.Add(control);
        void Rehost(object sender, FormClosedEventArgs e) => replacement.Controls.Add(control);
        if (!moveAfterManager)
        {
            original.FormClosed += Rehost;
        }

        original.Show();
        replacement.Show();
        using KioskModeManager manager = new() { ContainerControl = control, FullScreen = fullScreen };
        if (moveAfterManager)
        {
            original.FormClosed += Rehost;
        }

        original.Close();

        Assert.False(control.IsDisposed);
        Assert.Same(replacement, control.FindForm());
        Assert.True(PInvokeCore.PostMessage(control, PInvokeCore.WM_KEYDOWN, (nuint)Keys.F11));
        for (int attempt = 0; attempt < 100 && !manager.FullScreen; attempt++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.True(manager.FullScreen);
        Assert.Equal(FormBorderStyle.None, replacement.FormBorderStyle);
    }

    [WinFormsFact]
    public void KioskModeManager_ProcessMessage_KeyDownThenKeyUp_TogglesOnce()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };

        Message keyDownMessage = Message.Create(form.Handle, (int)PInvokeCore.WM_KEYDOWN, (nint)Keys.F11, 0);
        Message keyUpMessage = Message.Create(form.Handle, (int)PInvokeCore.WM_KEYUP, (nint)Keys.F11, 0);

        manager.TestAccessor.Dynamic.ProcessMessage(keyDownMessage);
        Assert.True(manager.FullScreen);

        manager.TestAccessor.Dynamic.ProcessMessage(keyUpMessage);
        Assert.True(manager.FullScreen);
    }

    [WinFormsFact]
    public void KioskModeManager_ProcessMessage_RepeatedKeyDown_DoesNotToggleAgain()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form
        };

        Message keyDownMessage = Message.Create(form.Handle, (int)PInvokeCore.WM_KEYDOWN, (nint)Keys.F11, 0);
        Message repeatedKeyDownMessage = Message.Create(
            form.Handle,
            (int)PInvokeCore.WM_KEYDOWN,
            (nint)Keys.F11,
            1 << 30);

        manager.TestAccessor.Dynamic.ProcessMessage(keyDownMessage);
        manager.TestAccessor.Dynamic.ProcessMessage(repeatedKeyDownMessage);

        Assert.True(manager.FullScreen);
    }

    [WinFormsFact]
    public void KioskModeManager_ProcessMessage_MouseMove_ShowsHiddenMousePointer()
    {
        using Form form = new();
        using KioskModeManager manager = new()
        {
            ContainerControl = form,
            MousePointerAutoHideDelay = 1,
            FullScreen = true
        };

        manager.TestAccessor.Dynamic.OnMousePointerAutoHideTimerTick(null, EventArgs.Empty);
        Assert.True(manager.TestAccessor.Dynamic._isCursorHidden);

        Message message = Message.Create(form.Handle, (int)PInvokeCore.WM_MOUSEMOVE, 0, 0);
        manager.TestAccessor.Dynamic.ProcessMessage(message);
        Timer timer = manager.TestAccessor.Dynamic._mousePointerAutoHideTimer;

        Assert.False(manager.TestAccessor.Dynamic._isCursorHidden);
        Assert.True(timer.Enabled);
        Assert.Equal(1, timer.Interval);
    }

    /// <summary>
    ///  Reproduces designer-generated component disposal after FormClosed.
    /// </summary>
    private class ComponentForm(Container components) : Form
    {
        public Rectangle BoundsInClosingOverride;

        /// <inheritdoc/>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            BoundsInClosingOverride = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            base.OnFormClosing(e);
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    private class SubKioskModeManager : KioskModeManager
    {
        public new bool DesignMode => base.DesignMode;

        public new void OnContainerControlChanged(EventArgs e)
            => base.OnContainerControlChanged(e);

        public new void OnFullScreenChanged(EventArgs e)
            => base.OnFullScreenChanged(e);
    }
}
#endif
