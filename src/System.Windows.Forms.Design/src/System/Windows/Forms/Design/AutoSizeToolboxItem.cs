// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing.Design;

namespace System.Windows.Forms.Design;

/// <summary>
///  Enables automatic sizing for controls created from the toolbox.
/// </summary>
internal sealed class AutoSizeToolboxItem : ToolboxItem
{
    public AutoSizeToolboxItem()
    {
    }

    public AutoSizeToolboxItem(Type toolType) : base(toolType)
    {
    }

    /// <inheritdoc/>
    protected override IComponent[]? CreateComponentsCore(IDesignerHost? host)
    {
        IComponent[]? components = base.CreateComponentsCore(host);
        if (components is [Control control, ..])
        {
            control.AutoSize = true;
        }

        return components;
    }
}
