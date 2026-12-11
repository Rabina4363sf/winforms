// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#nullable disable

using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Windows.Forms.VisualStyles;
using Microsoft.DotNet.RemoteExecutor;
using Microsoft.Win32;

namespace System.Windows.Forms.Tests;

public partial class ApplicationTests
{
    [WinFormsFact]
    public void Application_CurrentCulture_Get_ReturnsExpected()
    {
        Assert.Same(Thread.CurrentThread.CurrentCulture, Application.CurrentCulture);
    }

    public static IEnumerable<object[]> CurrentCulture_Set_TestData()
    {
        yield return new object[] { CultureInfo.InvariantCulture, 0x7Fu };
        yield return new object[] { new CultureInfo("en"), 0x9u };
        yield return new object[] { new CultureInfo("fr-FR"), 0x40Cu };
        yield return new object[] { new CultureInfo("en-DK"), 0xC00u };
        yield return new object[] { new CultureInfo("haw"), 0x00000075u };
        yield return new object[] { new CultureInfo("en-US"), 0x00000409u };
        yield return new object[] { new CultureInfo("de-DE_phoneb"), 0x00010407u };
        yield return new object[] { new CustomLCIDCultureInfo(10), 0x409u };
        yield return new object[] { new CustomLCIDCultureInfo(0), 0x409u };
        yield return new object[] { new CustomLCIDCultureInfo(-1), 0x409u };
    }

    [WinFormsFact(Skip = "Crash with AbandonedMutexException. See: https://github.com/dotnet/arcade/issues/5325")]
    public void Application_CurrentCulture_Set_GetReturnsExpected()
    {
        RemoteExecutor.Invoke(() =>
        {
            foreach (object[] testData in CurrentCulture_Set_TestData())
            {
                CultureInfo value = (CultureInfo)testData[0];
                uint expectedLcid = (uint)testData[1];

                CultureInfo oldValue = Application.CurrentCulture;
                try
                {
                    Application.CurrentCulture = value;
                    Assert.Same(value, Application.CurrentCulture);
                    Assert.Same(value, Thread.CurrentThread.CurrentCulture);
                    Assert.Same(value, CultureInfo.CurrentCulture);
                    Assert.Equal(expectedLcid, PInvokeCore.GetThreadLocale());

                    // Set same.
                    Application.CurrentCulture = value;
                    Assert.Same(value, Application.CurrentCulture);
                    Assert.Same(value, Thread.CurrentThread.CurrentCulture);
                    Assert.Same(value, CultureInfo.CurrentCulture);
                    Assert.Equal(expectedLcid, PInvokeCore.GetThreadLocale());
                }
                finally
                {
                    Application.CurrentCulture = oldValue;
                }
            }
        }).Dispose();
    }

    [WinFormsFact]
    public void Application_CurrentCulture_SetNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>("value", () => Application.CurrentCulture = null);
    }

    [WinFormsFact(Skip = "Crash with AbandonedMutexException. See: https://github.com/dotnet/arcade/issues/5325")]
    public void Application_EnableVisualStyles_InvokeBeforeGettingRenderWithVisualStyles_Success()
    {
        RemoteExecutor.Invoke(() =>
        {
            Application.EnableVisualStyles();
            Assert.True(Application.UseVisualStyles);
            Assert.True(Application.RenderWithVisualStyles);
        }).Dispose();
    }

    [WinFormsFact(Skip = "Crash with AbandonedMutexException. See: https://github.com/dotnet/arcade/issues/5325")]
    public void Application_EnableVisualStyles_InvokeAfterGettingRenderWithVisualStyles_Success()
    {
        // This is not a recommended scenario per
        // https://docs.microsoft.com/dotnet/api/system.windows.forms.application.enablevisualstyles
        // EnableVisualStyles should be executed before any control-related code is.
        RemoteExecutor.Invoke(() =>
        {
            Assert.False(Application.UseVisualStyles);
            Assert.False(Application.RenderWithVisualStyles);

            Application.EnableVisualStyles();
            Assert.True(Application.UseVisualStyles, "New Visual Styles will not be applied on WinForms app. This is a high priority bug and must be looked into");
            Assert.True(Application.RenderWithVisualStyles);
        }).Dispose();
    }

    [WinFormsFact]
    public void Application_OpenForms_Get_ReturnsExpected()
    {
        FormCollection forms = Application.OpenForms;
        Assert.Same(forms, Application.OpenForms);
    }

    [WinFormsFact]
    public void Application_VisualStyleState_Get_ReturnsExpected()
    {
        VisualStyleState state = Application.VisualStyleState;
        Assert.True(Enum.IsDefined(state));
        Assert.Equal(state, Application.VisualStyleState);
    }

    [WinFormsTheory(Skip = "Crash with AbandonedMutexException. See: https://github.com/dotnet/arcade/issues/5325")]
    [EnumData<VisualStyleState>]
    [InvalidEnumData<VisualStyleState>]
    public void Application_VisualStyleState_Set_ReturnsExpected(VisualStyleState valueParam)
    {
        // This needs to be in RemoteExecutor.Invoke because changing Application.VisualStyleState
        // sends WM_THEMECHANGED to all controls, which can cause a deadlock if another test fails.
        RemoteExecutor.Invoke((valueString) =>
        {
            VisualStyleState value = Enum.Parse<VisualStyleState>(valueString);
            VisualStyleState state = Application.VisualStyleState;
            try
            {
                Application.VisualStyleState = value;
                Assert.Equal(value, Application.VisualStyleState);
            }
            finally
            {
                Application.VisualStyleState = state;
            }
        }, valueParam.ToString());
    }

    [Fact]
    public void Application_EnableVisualStyles_ManifestResourceExists()
    {
        // Check to make sure the manifest we use for single file publishing is present
        using Stream stream = typeof(Application).Module.Assembly.GetManifestResourceStream(
            "System.Windows.Forms.XPThemes.manifest");
        Assert.NotNull(stream);
    }

#pragma warning disable SYSLIB5002 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.

    [Fact]
    public void Application_SetColorMode_PlausibilityTests()
    {
        using RemoteInvokeHandle handle = RemoteExecutor.Invoke(() =>
        {
            if (SystemInformation.HighContrast)
            {
                // We don't run this test in HighContrast mode.
                return;
            }

            SystemColorMode systemColorMode = Application.SystemColorMode;

            Application.SetColorMode(SystemColorMode.Classic);
            Assert.False(Application.IsDarkModeEnabled);
            Assert.Equal(SystemColorMode.Classic, Application.ColorMode);
            Assert.False(SystemColors.UseAlternativeColorSet);

            Application.SetColorMode(SystemColorMode.Dark);
            Assert.True(Application.IsDarkModeEnabled);
            Assert.Equal(SystemColorMode.Dark, Application.ColorMode);
            Assert.True(SystemColors.UseAlternativeColorSet);

            Application.SetColorMode(SystemColorMode.System);
            Assert.False(Application.IsDarkModeEnabled ^ systemColorMode == SystemColorMode.Dark);
            Assert.Equal(SystemColorMode.System, Application.ColorMode);
            Assert.False(SystemColors.UseAlternativeColorSet ^ systemColorMode == SystemColorMode.Dark);
        });

        Assert.Equal(RemoteExecutor.SuccessExitCode, handle.ExitCode);
    }

    [Fact]
    public void Application_SetDefaultVisualStylesMode_IsWriteOnce()
    {
        using RemoteInvokeHandle handle = RemoteExecutor.Invoke(() =>
        {
            VisualStylesMode expectedInitialMode = Application.UseVisualStyles
                ? VisualStylesMode.Classic
                : VisualStylesMode.Disabled;
            Assert.Equal(expectedInitialMode, Application.DefaultVisualStylesMode);

            Application.SetDefaultVisualStylesMode(VisualStylesMode.Net11);
            Assert.Equal(
                Application.UseVisualStyles ? VisualStylesMode.Net11 : VisualStylesMode.Disabled,
                Application.DefaultVisualStylesMode);

            // Setting the same value again is allowed.
            Application.SetDefaultVisualStylesMode(VisualStylesMode.Net11);

            // Setting a different value after the mode has been established throws.
            Assert.Throws<InvalidOperationException>(
                () => Application.SetDefaultVisualStylesMode(VisualStylesMode.Latest));
        });

        Assert.Equal(RemoteExecutor.SuccessExitCode, handle.ExitCode);
    }

#pragma warning restore SYSLIB5002

#if NET11_0_OR_GREATER
    [WinFormsFact]
    public void Application_DefaultFormRevealMode_Default_ReturnsInherit()
    {
        // Run in an isolated child process: DefaultFormRevealMode is process-wide state, and other tests
        // in this shared-process test binary may have already called SetDefaultFormRevealMode.
        RemoteExecutor.Invoke(() =>
        {
            Assert.Equal(FormRevealMode.Inherit, Application.DefaultFormRevealMode);
        }).Dispose();
    }

    [WinFormsTheory]
    [InlineData(FormRevealMode.Classic)]
    [InlineData(FormRevealMode.Deferred)]
    [InlineData(FormRevealMode.Inherit)]
    public void Application_SetDefaultFormRevealMode_GetReturnsExpected(FormRevealMode mode)
    {
        Application.SetDefaultFormRevealMode(mode);
        Assert.Equal(mode, Application.DefaultFormRevealMode);
    }

    [WinFormsFact]
    public void Application_SetDefaultFormRevealMode_Invalid_ThrowsInvalidEnumArgumentException()
    {
        Assert.Throws<InvalidEnumArgumentException>(
            "mode",
            () => Application.SetDefaultFormRevealMode((FormRevealMode)int.MaxValue));
    }

    [WinFormsFact]
    public void Application_IsFormRevealDeferred_Classic_ReturnsFalse()
    {
        Application.SetDefaultFormRevealMode(FormRevealMode.Classic);
        Assert.False(Application.IsFormRevealDeferred);
    }

    [WinFormsFact]
    public void Application_IsFormRevealDeferred_Deferred_ReturnsTrue()
    {
        Application.SetDefaultFormRevealMode(FormRevealMode.Deferred);
        Assert.True(Application.IsFormRevealDeferred);
    }

    [WinFormsFact]
    public void Application_IsFormRevealDeferred_Inherit_MatchesIsDarkModeEnabled()
    {
        Application.SetDefaultFormRevealMode(FormRevealMode.Inherit);
        Assert.Equal(Application.IsDarkModeEnabled, Application.IsFormRevealDeferred);
    }
#endif

    [WinFormsFact]
    public void Application_DefaultFont_ReturnsNull_IfNoFontSet()
    {
        var applicationTestAccessor = typeof(Application).TestAccessor.Dynamic;
        Assert.Null(applicationTestAccessor.s_defaultFont);
        Assert.Null(applicationTestAccessor.s_defaultFontScaled);
        Assert.Null(Application.DefaultFont);
    }

    [WinFormsFact]
    public void Application_DefaultFont_Returns_DefaultFont_IfNotScaled()
    {
        var applicationTestAccessor = typeof(Application).TestAccessor.Dynamic;
        Assert.Null(applicationTestAccessor.s_defaultFont);
        Assert.Null(applicationTestAccessor.s_defaultFontScaled);

        Font customFont = (Font)SystemFonts.CaptionFont.Clone();
        try
        {
            applicationTestAccessor.s_defaultFont = customFont;

            AreFontEqual(customFont, Application.DefaultFont);
        }
        finally
        {
            customFont.Dispose();
            applicationTestAccessor.s_defaultFont = null;
            applicationTestAccessor.s_defaultFontScaled?.Dispose();
            applicationTestAccessor.s_defaultFontScaled = null;
        }
    }

    [WinFormsFact]
    public void Application_DefaultFont_Returns_ScaledDefaultFont_IfScaled()
    {
        var applicationTestAccessor = typeof(Application).TestAccessor.Dynamic;
        Assert.Null(applicationTestAccessor.s_defaultFont);
        Assert.Null(applicationTestAccessor.s_defaultFontScaled);

        Font font = new(new FontFamily("Arial"), 12f);
        Font scaled = new(new FontFamily("Arial"), 16f);
        try
        {
            applicationTestAccessor.s_defaultFont = font;
            applicationTestAccessor.s_defaultFontScaled = scaled;

            AreFontEqual(scaled, Application.DefaultFont);
        }
        finally
        {
            applicationTestAccessor.s_defaultFont = null;
            applicationTestAccessor.s_defaultFontScaled = null;
            font.Dispose();
            scaled.Dispose();
        }
    }

    [WinFormsFact]
    public void Application_SetDefaultFont_SetNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>("font", () => Application.SetDefaultFont(null));
    }

    [WinFormsFact]
    public void Application_SetDefaultFont_AfterHandleCreated_InvalidOperationException()
    {
        using Control control = new();
        NativeWindow window = new();
        window.AssignHandle(control.Handle);

        Assert.Throws<InvalidOperationException>(() => Application.SetDefaultFont(SystemFonts.CaptionFont));
    }

    [WinFormsFact]
    public void Application_SetDefaultFont_SystemFont()
    {
        var applicationTestAccessor = typeof(Application).TestAccessor.Dynamic;
        Font font = applicationTestAccessor.s_defaultFont;
        font.Should().BeNull();
        font = applicationTestAccessor.s_defaultFontScaled;
        font.Should().BeNull();

        // This a unholy, but generally at this stage NativeWindow.AnyHandleCreated=true,
        // And we won't be able to set the font, unless we flip the bit
        var nativeWindowTestAccessor = typeof(NativeWindow).TestAccessor.Dynamic;
        bool currentAnyHandleCreated = nativeWindowTestAccessor.t_anyHandleCreated;
        try
        {
            nativeWindowTestAccessor.t_anyHandleCreated = false;
            using Font sysFont = SystemFonts.CaptionFont;
            sysFont.IsSystemFont.Should().BeTrue();
            Application.SetDefaultFont(sysFont);
            font = applicationTestAccessor.s_defaultFontScaled;
            font.Should().BeNull();
            // Because we set default font to system font, then in this test it must not be changed,
            // unless, of course, after calling SystemFonts.CaptionFont and this check
            // HKCU\Software\Microsoft\Accessibility\TextScaleFactor is not changed
            Application.DefaultFont.Should().BeSameAs(sysFont);

            // create fake system font
            using Font fakeSysFont = sysFont.WithSize(sysFont.Size * 1.25f);
            // set IsSystemFont flag
            fakeSysFont.TestAccessor.Dynamic.SetSystemFontName(sysFont.SystemFontName);
            fakeSysFont.IsSystemFont.Should().BeTrue();
            Application.SetDefaultFont(fakeSysFont);
            font = applicationTestAccessor.s_defaultFontScaled;
            font.Should().BeNull();
            Application.DefaultFont.Should().NotBe(fakeSysFont, "Because we got a new real system font.");
            Application.DefaultFont.Should().NotBeSameAs(sysFont, "Because we got a new system font.");
            Application.DefaultFont.Should().Be(sysFont, "Because the new system font is the same as our original system font.");
        }
        finally
        {
            // Flip the bit back
            nativeWindowTestAccessor.t_anyHandleCreated = currentAnyHandleCreated;
            applicationTestAccessor.s_defaultFont?.Dispose();
            applicationTestAccessor.s_defaultFont = null;
        }
    }

    [WinFormsFact]
    public void Application_SetDefaultFont_NonSystemFont()
    {
        var applicationTestAccessor = typeof(Application).TestAccessor.Dynamic;
        Font font = applicationTestAccessor.s_defaultFont;
        font.Should().BeNull();
        font = applicationTestAccessor.s_defaultFontScaled;
        font.Should().BeNull();

        using Font customFont = new(new FontFamily("Arial"), 12f);
        customFont.IsSystemFont.Should().BeFalse();

        // This a unholy, but generally at this stage NativeWindow.AnyHandleCreated=true,
        // And we won't be able to set the font, unless we flip the bit
        var nativeWindowTestAccessor = typeof(NativeWindow).TestAccessor.Dynamic;
        bool currentAnyHandleCreated = nativeWindowTestAccessor.t_anyHandleCreated;
        try
        {
            nativeWindowTestAccessor.t_anyHandleCreated = false;
            Application.SetDefaultFont(customFont);
            font = applicationTestAccessor.s_defaultFontScaled;
            if (!OsVersion.IsWindows10_1507OrGreater())
            {
                font.Should().BeNull();
                Application.DefaultFont.Should().BeSameAs(customFont);
                return;
            }

            // Retrieve the text scale factor, which is set via Settings > Display > Make Text Bigger.
            using RegistryKey key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Accessibility");
            int textScale = (int)(key?.GetValue("TextScaleFactor", 100) ?? 100);
            if (textScale == 100) // Application.DefaultFont must be the same
            {
                font.Should().BeNull("Because TextScaleFactor == 100.");
                Application.DefaultFont.Should().BeSameAs(customFont, "Because TextScaleFactor == 100.");
            }
            else // Application.DefaultFont must be a new scaled font
            {
                font.Should().NotBeNull("Because TextScaleFactor != 100.");
                Application.DefaultFont.Should().NotBe(customFont, "Because textScaleFactor != 100 and we got a new scaled font.");
            }
        }
        finally
        {
            // Flip the bit back
            nativeWindowTestAccessor.t_anyHandleCreated = currentAnyHandleCreated;
            applicationTestAccessor.s_defaultFont?.Dispose();
            applicationTestAccessor.s_defaultFont = null;
            applicationTestAccessor.s_defaultFontScaled?.Dispose();
            applicationTestAccessor.s_defaultFontScaled = null;
        }
    }

    [WinFormsTheory]
    [InvalidEnumData<HighDpiMode>]
    public void Application_SetHighDpiMode_SetInvalidValue_ThrowsInvalidEnumArgumentException(HighDpiMode value)
    {
        Assert.Throws<InvalidEnumArgumentException>("highDpiMode", () => Application.SetHighDpiMode(value));
    }

    /// <summary>
    ///  Test <see cref="Application.Exit()"/> fire Closing events in correct order for MDI windows.
    /// </summary>
    /// <param name="mainMDIFormCountParam">Count of MdiContainers. If == 1 then main form is MdiContainer.</param>
    /// <param name="childFormCountParam">Count of MDI child.</param>
    [WinFormsTheory]
    [InlineData(1, 0)]
    [InlineData(1, 1)]
    [InlineData(1, 3)]
    [InlineData(2, 0)]
    [InlineData(2, 1)]
    [InlineData(2, 3)]
    [InlineData(3, 0)]
    [InlineData(3, 1)]
    [InlineData(3, 3)]
    public void Application_Exit_MDIFormClosing_Order(int mainMDIFormCountParam, int childFormCountParam)
    {
        Assert.True(mainMDIFormCountParam > 0);
        Assert.True(childFormCountParam > -1);
        Assert.True(mainMDIFormCountParam < 10);  // to not flood
        Assert.True(childFormCountParam < 10); // to not flood

        RemoteExecutor.Invoke((mainMDIFormCountString, childFormCountString) =>
        {
            int mainMDIFormCount = int.Parse(mainMDIFormCountString);
            int childFormCount = int.Parse(childFormCountString);

            Application.EnableVisualStyles();
            using Form mainForm = new Form();
            Assert.Empty(Application.OpenForms);
            Dictionary<object, int> formClosingProcessed = new(mainMDIFormCount);
            Dictionary<object, int> formClosedProcessed = new(mainMDIFormCount);
            bool exitCalled = false;

            if (mainMDIFormCount == 1) // main form is MdiContainer
            {
                AddMDI(mainForm);
            }
            else
            {
                mainForm.Show();
                for (int i = 0; i < mainMDIFormCount; i++)
                {
                    AddMDI(new Form());
                }
            }

            try
            {
                Application.Exit();
            }
            finally
            {
                exitCalled = true;
            }

            Assert.Equal(mainMDIFormCount + mainMDIFormCount * childFormCount, formClosingProcessed.Values.Sum());
            Assert.Equal(mainMDIFormCount + mainMDIFormCount * childFormCount, formClosedProcessed.Values.Sum());

            void AddMDI(Form mdiParent)
            {
                formClosingProcessed[mdiParent] = 0;
                formClosedProcessed[mdiParent] = 0;
                mdiParent.IsMdiContainer = true;
                mdiParent.FormClosing += (object sender, FormClosingEventArgs e) =>
                {
                    if (exitCalled)
                        return;

                    Assert.Equal(childFormCount, formClosingProcessed[sender]++);
                };

                mdiParent.FormClosed += (object sender, FormClosedEventArgs e) =>
                {
                    if (exitCalled)
                        return;

                    Assert.Equal(childFormCount, formClosedProcessed[sender]++);
                };

                mdiParent.Show();
                for (int i = 0; i < childFormCount; i++)
                {
                    var child = new Form
                    {
                        MdiParent = mdiParent
                    };

                    child.FormClosing += (object sender, FormClosingEventArgs e) =>
                    {
                        if (exitCalled)
                            return;

                        formClosingProcessed[(sender as Form).MdiParent]++;
                    };

                    child.FormClosed += (object sender, FormClosedEventArgs e) =>
                    {
                        if (exitCalled)
                            return;

                        formClosedProcessed[(sender as Form).MdiParent]++;
                    };

                    child.Show();
                }
            }
        }, mainMDIFormCountParam.ToString(), childFormCountParam.ToString()).Dispose();
    }

    /// <summary>
    ///  Test <see cref="Application.Exit()"/> fire Closing events in which we close existing and open new forms.
    /// </summary>
    /// <param name="childFormCountParam">Count of child forms.</param>
    /// <param name="removedFormCountParam">
    ///  Count of forms that we will remove during last form <see cref="Form.OnFormClosing(FormClosingEventArgs)"/>.
    /// </param>
    /// <param name="addFormCountParam">
    ///  Count of forms that we will add during last form <see cref="Form.OnFormClosing(FormClosingEventArgs)"/>.
    /// </param>
    /// <param name="cancelParam">If set to <see langword="true" /> we will cancel application exit process.</param>
    [WinFormsTheory]
    [InlineData(0, 0, 0, false)]
    [InlineData(0, 0, 1, false)]
    [InlineData(1, 1, 0, false)]
    [InlineData(1, 1, 1, false)]
    [InlineData(1, 1, 2, false)]
    [InlineData(2, 0, 0, false)]
    [InlineData(2, 0, 1, false)]
    [InlineData(2, 1, 1, false)]
    [InlineData(2, 2, 2, false)]
    [InlineData(2, 1, 4, false)]
    [InlineData(5, 4, 3, false)]
    [InlineData(5, 4, 5, false)]
    [InlineData(5, 5, 5, false)]
    [InlineData(0, 0, 0, true)]
    [InlineData(0, 0, 1, true)]
    [InlineData(1, 1, 0, true)]
    [InlineData(1, 1, 1, true)]
    [InlineData(1, 1, 2, true)]
    [InlineData(2, 0, 0, true)]
    [InlineData(2, 0, 1, true)]
    [InlineData(2, 1, 1, true)]
    [InlineData(2, 2, 2, true)]
    [InlineData(2, 1, 4, true)]
    [InlineData(5, 4, 3, true)]
    [InlineData(5, 4, 5, true)]
    [InlineData(5, 5, 5, true)]
    public void Application_Exit_OpenForms_Show_Close(int childFormCountParam, int removedFormCountParam, int addFormCountParam, bool cancelParam)
    {
        Assert.True(childFormCountParam > -1);
        Assert.True(removedFormCountParam > -1);
        Assert.True(addFormCountParam > -1);
        Assert.True(childFormCountParam < 10); // to not flood
        Assert.True(addFormCountParam < 10);  // to not flood
        Assert.True(removedFormCountParam <= childFormCountParam);
        Assert.True(childFormCountParam > 0 || removedFormCountParam == 0);

        RemoteExecutor.Invoke((childFormCountString, removedFormCountString, addFormCountString, cancelString) =>
        {
            int childFormCount = int.Parse(childFormCountString);
            int removedFormCount = int.Parse(removedFormCountString);
            int addFormCount = int.Parse(addFormCountString);
            bool cancel = bool.Parse(cancelString);

            Application.EnableVisualStyles();
            using Form mainForm = new Form();
            Assert.Empty(Application.OpenForms);
            int formClosingProcessed = 0;
            Form lastChild = null;
            bool exitCalled = false;
            bool lastChildProcessed = false;

            mainForm.FormClosing += (object sender, FormClosingEventArgs e) =>
            {
                if (exitCalled)
                    return;

                Assert.Equal(childFormCount + (childFormCount > 0 ? addFormCount : 0), formClosingProcessed);
                formClosingProcessed++;
                if (childFormCount == 0) // no child forms
                {
                    for (int j = 0; j < addFormCount; j++)
                    {
                        AddForm();
                    }

                    if (cancel)
                    {
                        e.Cancel = cancel;
                        formClosingProcessed--; // not count on e.Cancel == true
                    }
                }
            };

            mainForm.Show();
            for (int i = 0; i < childFormCount; i++)
            {
                Form other = new Form() { Text = "Child" };
                other.Show(mainForm);
                if (i == childFormCount - 1)
                    lastChild = other;

                other.FormClosing += (object sender, FormClosingEventArgs e) =>
                {
                    if (exitCalled)
                        return;

                    formClosingProcessed++;
                    if (sender == lastChild)
                    {
                        if (!lastChildProcessed)
                        {
                            lastChildProcessed = true;
                            if (removedFormCount > 0)
                            {
                                Random rnd = new Random();
                                for (int j = 0; j < removedFormCount; j++)
                                {
                                    Application.OpenForms[rnd.Next(1, Application.OpenForms.Count - 1)].Close();
                                }
                            }

                            for (int j = 0; j < addFormCount; j++)
                            {
                                AddForm();
                            }

                            if (cancel)
                            {
                                e.Cancel = cancel;
                                formClosingProcessed--; // not count on e.Cancel == true
                            }
                        }
                        else if (!cancel)
                        {
                            formClosingProcessed--; // need to compensate 2-d call on last child form
                        }
                    }
                };
            }

            try
            {
                Application.Exit();
            }
            finally
            {
                exitCalled = true;
            }

            if (!cancel)
            {
                Assert.Empty(Application.OpenForms);
                Assert.Equal(1 + childFormCount + addFormCount, formClosingProcessed);
            }
            else
            {
                Assert.Equal(1 + childFormCount + addFormCount - removedFormCount, Application.OpenForms.Count);
                Assert.Equal(removedFormCount, formClosingProcessed);
            }

            void AddForm()
            {
                Form add = new Form() { Text = "Add" };
                add.FormClosing += (object sender, FormClosingEventArgs e) =>
                {
                    if (exitCalled)
                        return;

                    formClosingProcessed++;
                };

                add.Show(mainForm);
            }
        }, childFormCountParam.ToString(), removedFormCountParam.ToString(), addFormCountParam.ToString(), cancelParam.ToString()).Dispose();
    }

    [Fact]
    public void Application_Exit_ConcurrentFormClose_DoesNotIndexRemovedForm()
    {
        RemoteExecutor.Invoke(() =>
        {
            TimeSpan timeout = TimeSpan.FromSeconds(10);
            using Form form = new();
            form.Show();
            Exception exitException = null;
            CancelEventArgs exitArgs = new();
            Thread exit = new(() =>
            {
                try
                {
                    Application.Exit(exitArgs);
                }
                catch (Exception exception)
                {
                    exitException = exception;
                }
            })
            {
                IsBackground = true
            };
            try
            {
                lock (FormCollection.CollectionSyncRoot)
                {
                    exit.Start();
                    Assert.True(SpinWait.SpinUntil(
                        () => (exit.ThreadState & global::System.Threading.ThreadState.WaitSleepJoin) != 0,
                        timeout));
                    form.Close();
                }

                Assert.True(exit.Join(timeout), "Application.Exit did not finish after the form closed.");
                Assert.Null(exitException);
                Assert.False(exitArgs.Cancel);
                Assert.Empty(Application.OpenForms);
            }
            finally
            {
                exit.Join(TimeSpan.FromSeconds(1));
            }
        }, new RemoteInvokeOptions { TimeOut = 60_000 }).Dispose();
    }

#if NET11_0_OR_GREATER
    [Fact]
    public void Application_Exit_CrossThreadKiosk_CancelledExitRestoresUsableFullScreen()
    {
        RemoteExecutor.Invoke(
            () => RunCrossThreadKioskExit(cancel: true, reenterExit: false),
            new RemoteInvokeOptions { TimeOut = 60_000 }).Dispose();
    }

    [Fact]
    public void Application_Exit_CrossThreadKiosk_SuccessfulExitCleansUp()
    {
        RemoteExecutor.Invoke(
            () => RunCrossThreadKioskExit(cancel: false, reenterExit: false),
            new RemoteInvokeOptions { TimeOut = 60_000 }).Dispose();
    }

    [Fact]
    public void Application_Exit_CrossThreadKiosk_RestorationStyleChangedCanExitOnOwningThread()
    {
        RemoteExecutor.Invoke(
            () => RunCrossThreadKioskExit(cancel: false, reenterExit: true),
            new RemoteInvokeOptions { TimeOut = 60_000 }).Dispose();
    }

    [Fact]
    public void Application_Exit_CrossThreadKiosk_DuringHandleRecreationRestoresOnOwningThread()
    {
        RemoteExecutor.Invoke(
            () => RunCrossThreadKioskExit(cancel: true, reenterExit: false, recreateHandle: true),
            new RemoteInvokeOptions { TimeOut = 60_000 }).Dispose();
    }

    private static void RunCrossThreadKioskExit(bool cancel, bool reenterExit, bool recreateHandle = false)
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        const int autoHideDelay = 60_000;
        ManualResetEventSlim ready = new(initialState: false);
        ManualResetEventSlim verified = new(initialState: false);
        ManualResetEventSlim exitFinished = new(initialState: false);
        ManualResetEventSlim recreationFinished = new(initialState: false);
        Form form = null;
        KioskModeManager manager = null;
        Timer timer = null;
        Exception ownerException = null;
        Exception callerException = null;
        int ownerThreadId = 0;
        int callerThreadId = 0;
        int closingCount = 0;
        int restorationThreadId = 0;
        bool reentrantExitReturned = false;
        Rectangle originalBounds = default;

        Control.CheckForIllegalCrossThreadCalls = true;
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException, threadScope: false);

        Thread owner = new(() =>
        {
            try
            {
                ownerThreadId = Environment.CurrentManagedThreadId;
                using Form ownedForm = recreateHandle ? new HandleRecreationForm() : new Form();
                ownedForm.StartPosition = FormStartPosition.Manual;
                ownedForm.Bounds = new Rectangle(100, 100, 320, 240);
                using KioskModeManager ownedManager = new()
                {
                    ContainerControl = ownedForm,
                    MousePointerAutoHideDelay = autoHideDelay,
                    TopMostInFullScreen = true
                };
                form = ownedForm;
                manager = ownedManager;

                ownedForm.FormClosing += (sender, e) =>
                {
                    if (e.CloseReason != CloseReason.ApplicationExitCall)
                    {
                        return;
                    }

                    // Application.Exit has always raised public FormClosing on its calling thread.
                    Assert.Equal(callerThreadId, Environment.CurrentManagedThreadId);
                    Assert.False(ownedManager.FullScreen);
                    Assert.Equal(FormBorderStyle.Sizable, ownedForm.FormBorderStyle);
                    Assert.False(timer.Enabled);
                    closingCount++;
                    e.Cancel = cancel;
                };
                ownedForm.Shown += (sender, e) => ownedForm.BeginInvoke((Action)(() =>
                {
                    originalBounds = ownedForm.Bounds;
                    ownedManager.FullScreen = true;
                    timer = ownedManager.TestAccessor.Dynamic._mousePointerAutoHideTimer;
                    Assert.True(timer.Enabled);
                    Assert.Equal(FormBorderStyle.None, ownedForm.FormBorderStyle);
                    ownedForm.StyleChanged += (sender, e) =>
                    {
                        if (restorationThreadId != 0 || ownedForm.FormBorderStyle != FormBorderStyle.Sizable)
                        {
                            return;
                        }

                        restorationThreadId = Environment.CurrentManagedThreadId;
                        Assert.Equal(ownerThreadId, restorationThreadId);
                        if (reenterExit)
                        {
                            Application.Exit();
                            reentrantExitReturned = true;
                        }
                    };
                    if (ownedForm is HandleRecreationForm recreatingForm)
                    {
                        recreatingForm.BeforeRecreate = () =>
                        {
                            Assert.False(ownedForm.IsHandleCreated);
                            Assert.Contains(ownedForm, Application.OpenForms.Cast<Form>());
                            ready.Set();
                            long deadline = Environment.TickCount64 + (long)timeout.TotalMilliseconds;
                            while (!exitFinished.Wait(1) && Environment.TickCount64 < deadline)
                            {
                                Application.DoEvents();
                            }

                            Assert.True(exitFinished.IsSet, "Application.Exit did not finish during handle recreation.");
                        };
                        recreatingForm.RecreateWindowHandle();
                        recreatingForm.BeforeRecreate = null;
                        recreationFinished.Set();
                    }
                    else
                    {
                        ready.Set();
                    }
                }));

                Application.Run(ownedForm);
                Assert.True(ownedForm.IsDisposed);
                Assert.False(ownedManager.FullScreen);
                Assert.False(timer.Enabled);
                Assert.Null(ownedManager.TestAccessor.Dynamic._targetForm);
                Assert.Null(ownedManager.TestAccessor.Dynamic._messageFilter);
            }
            catch (Exception exception)
            {
                ownerException = exception;
            }
            finally
            {
                ready.Set();
                recreationFinished.Set();
            }
        })
        {
            IsBackground = true
        };
        owner.SetApartmentState(ApartmentState.STA);

        Thread caller = new(() =>
        {
            try
            {
                callerThreadId = Environment.CurrentManagedThreadId;
                Assert.True(ready.Wait(timeout), "The kiosk message loop did not start.");
                if (ownerException is not null)
                {
                    ExceptionDispatchInfo.Throw(ownerException);
                }

                CancelEventArgs exitArgs = new();
                Application.Exit(exitArgs);

                Assert.Equal(cancel, exitArgs.Cancel);
                Assert.Equal(1, closingCount);
                Assert.Equal(ownerThreadId, restorationThreadId);
                Assert.Equal(reenterExit, reentrantExitReturned);
                if (recreateHandle)
                {
                    exitFinished.Set();
                    Assert.True(recreationFinished.Wait(timeout), "The kiosk handle was not recreated.");
                }

                if (cancel)
                {
                    form.BeginInvoke((Action)(() =>
                    {
                        try
                        {
                            Assert.True(Application.MessageLoop);
                            Assert.False(form.IsDisposed);
                            Assert.Contains(form, Application.OpenForms.Cast<Form>());
                            Assert.True(manager.FullScreen);
                            Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
                            Assert.True(form.TopMost);
                            Assert.True(timer.Enabled);
                            Assert.Equal(autoHideDelay, timer.Interval);

                            manager.FullScreen = false;
                            Assert.Equal(FormBorderStyle.Sizable, form.FormBorderStyle);
                            Assert.Equal(originalBounds, form.Bounds);
                            Assert.False(form.TopMost);
                            Assert.False(timer.Enabled);

                            manager.FullScreen = true;
                            Assert.True(manager.FullScreen);
                            Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
                            Assert.True(timer.Enabled);
                            manager.MousePointerAutoHideDelay = 0;
                            Assert.False(timer.Enabled);
                            manager.MousePointerAutoHideDelay = autoHideDelay;
                            Assert.True(timer.Enabled);
                        }
                        catch (Exception exception)
                        {
                            ownerException = exception;
                        }
                        finally
                        {
                            verified.Set();
                        }
                    }));
                    Assert.True(verified.Wait(timeout), "The cancelled kiosk message loop stopped responding.");
                }
            }
            catch (Exception exception)
            {
                callerException = exception;
            }
            finally
            {
                exitFinished.Set();
            }
        })
        {
            IsBackground = true
        };
        caller.SetApartmentState(ApartmentState.STA);

        owner.Start();
        caller.Start();
        try
        {
            Assert.True(caller.Join(TimeSpan.FromSeconds(30)), "Application.Exit deadlocked while restoring the kiosk form.");
            if (recreateHandle)
            {
                Assert.True(recreationFinished.Wait(timeout), "The kiosk handle was not recreated.");
            }

            if (callerException is not null)
            {
                ExceptionDispatchInfo.Throw(callerException);
            }

            if (cancel)
            {
                RequestOwnerCleanup();
            }

            Assert.True(owner.Join(timeout), "The kiosk message loop did not exit.");
            if (ownerException is not null)
            {
                ExceptionDispatchInfo.Throw(ownerException);
            }

            Assert.Empty(Application.OpenForms);
        }
        finally
        {
            RequestOwnerCleanup();
            bool callerStopped = caller.Join(TimeSpan.FromSeconds(1));
            bool ownerStopped = owner.Join(TimeSpan.FromSeconds(1));
            if (callerStopped && ownerStopped)
            {
                ready.Dispose();
                verified.Dispose();
                exitFinished.Dispose();
                recreationFinished.Dispose();
            }
        }

        void RequestOwnerCleanup()
        {
            if (owner.IsAlive && form is { IsHandleCreated: true, IsDisposed: false })
            {
                try
                {
                    form.BeginInvoke((Action)form.Close);
                }
                catch (InvalidOperationException)
                {
                    // The loop may have disposed the form between the check and BeginInvoke.
                }
            }
        }
    }

    /// <summary>
    ///  Exposes the handle-free phase of recreation for cross-thread exit tests.
    /// </summary>
    private sealed class HandleRecreationForm : Form
    {
        internal Action BeforeRecreate { get; set; }

        internal void RecreateWindowHandle() => RecreateHandle();

        /// <inheritdoc/>
        protected override void CreateHandle()
        {
            if (RecreatingHandle)
            {
                BeforeRecreate?.Invoke();
            }

            base.CreateHandle();
        }
    }
#endif

    private static void AreFontEqual(Font expected, Font actual)
    {
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.SizeInPoints, actual.SizeInPoints);
        Assert.Equal(expected.GdiCharSet, actual.GdiCharSet);
        Assert.Equal(expected.Style, actual.Style);
    }

    private class CustomLCIDCultureInfo : CultureInfo
    {
        private readonly int _lcid;

        public CustomLCIDCultureInfo(int lcid) : base("en-US")
        {
            _lcid = lcid;
        }

        public override int LCID => _lcid;
    }
}
