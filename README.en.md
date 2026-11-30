# Element Plus for Unity

<center> Bringing <a href="https://element-plus.org/zh-CN">Element Plus</a> to Unity!</center>

<a> </a>

<center> <a href="README.md">中文</a> | English </center>

<a> </a>

------

Element Plus for Unity ports 111 components and 6 plugins from Element Plus, the Vue UI component library, to Unity's UI Toolkit.

The project is experimental and uses the pre-release Unity version 7000.0.0a22. **Use with caution in production.**

Light mode is currently supported. See `Runtime/Styles/ElementPlus.uss` for details.

See the full port inventory [here](Documentation~/PortInventory.md).

## Installation

### Import a release

#### Install by opening the Unity Package file

This is the recommended method.

Download the latest Unity Package from the [Releases](https://github.com/Ayathmi/element-plus-for-unity/releases) page and open it with the target version of the Unity Editor to import it.

Or, in your Unity project, choose **Assets -> Import Package -> Custom Package…**, select the `com.ayathmi.elements-plus-for-unity-<version>.unitypackage` downloaded from [Releases](https://github.com/Ayathmi/element-plus-for-unity/releases), and import it.

#### Install from Git

Open Unity's Package Manager, click **the plus button in the upper-left corner -> Install package from git URL…**, paste the URL below, and click **Install**.

```text
https://github.com/Ayathmi/element-plus-for-unity.git
```

To install a specific version, append a Git tag to the URL as shown below.

```text
https://github.com/Ayathmi/element-plus-for-unity.git#v0.1.0-preview.2
```

You can also add the following entry to your Unity project's `Packages/manifest.json` under `dependencies`.

```json
{
  "dependencies": {
    "com.ayathmi.elements-plus-for-unity": "https://github.com/Ayathmi/element-plus-for-unity.git"
  }
}
```

### Install from source

Clone the repository locally.

```text
git clone https://github.com/Ayathmi/element-plus-for-unity.git
```

In Package Manager, choose **Install package from disk…**, select `package.json` at the repository root, and confirm the installation.

You can also place the contents of the repository under `Packages/com.ayathmi.elements-plus-for-unity` in your project.

## Preview the components

When installed via `.unitypackage`, runtime assets are under `Assets/com.ayathmi.elements-plus-for-unity`, with examples in its `Samples` folder.

When installed from Git or source, controls are under `Packages/com.ayathmi.elements-plus-for-unity`. You can import the examples you want from the **Samples** tab in Package Manager.

| Sample | Contents |
| --- | --- |
| Component Gallery | General controls, layout, forms, navigation, and selection |
| Picker Gallery | Date, time, color, and range selection |
| Collection Gallery | Tables, trees, transfer lists, and virtual lists |
| Overlay Gallery | Dialogs, drawers, popovers, messages, and media |
| Utility Gallery | Guided tours, watermarks, accordions, and carousels |

## Use the components

Reference the UXML templates under `Runtime`, or place `ElementPlus.UI` controls directly inside a root element that loads the corresponding USS.

- Use `ElFormItem` elements with field names in a form. Set `Required` or provide a validation function, and submit with `ElForm.Submit()`.
- In `ElSelect`, declare `ElOption` elements or call `SetOptions`. Use `ElSelectV2` for lists that need to recycle rendered rows. Use `ElCascaderPanel` for cascading option groups.
- Supply image loading, file picking, and upload transport callbacks through the runtime APIs.

## References

[Element Plus](https://github.com/element-plus/element-plus)

## License

[MIT](LICENSE.md)
