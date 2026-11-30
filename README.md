# Element Plus for Unity

<center> 把<a href="https://element-plus.org/zh-CN">Element Plus</a>移植到Unity!</center>

<a> </a>

<center> 中文 | <a href="README.en.md">English</a> </center>

<a> </a>

------

Element Plus for Unity移植了Vue UI组件库Element Plus的111个组件和6个插件到Unity的UI Toolkit。

项目处于试验期，基于非正式版本的Unity 7000.0.0a22，**谨慎选用于生产环境**。

目前支持浅色模式，详情参看`Runtime/Styles/ElementPlus.uss`。

完整移植清单详见[此处](Documentation~/PortInventory.md)。

## 安装

### 导入发行版

#### 直接运行Unity Package文件以安装

推荐使用此方法。

从[发行版](https://github.com/Ayathmi/element-plus-for-unity/releases)页面下载最新的Unity Package，使用目标版本的Unity编辑器打开以导入。

或在Unity工程中选择**Assets -> Import Package -> Custom Package…**，选中从[发行版](https://github.com/Ayathmi/element-plus-for-unity/releases)下载的 `com.ayathmi.elements-plus-for-unity-<version>.unitypackage`并导入。

#### 从Git安装

打开 Unity 的 Package Manager，点击**左上角加号 -> Install package from git URL…**，粘贴下方地址并**Install**。

```text
https://github.com/Ayathmi/element-plus-for-unity.git
```

如果要指定安装的版本，可在地址末尾加上Git标签，例如：

```text
https://github.com/Ayathmi/element-plus-for-unity.git#v0.1.0-preview.2
```

或者，你也可以把以下内容加到Unity工程的`Packages/manifest.json`的`dependencies`中。

```json
{
  "dependencies": {
    "com.ayathmi.elements-plus-for-unity": "https://github.com/Ayathmi/element-plus-for-unity.git"
  }
}
```

### 从源码安装

克隆仓库到本地：

```text
git clone https://github.com/Ayathmi/element-plus-for-unity.git
```

在Package Manager中使用 **Install package from disk…**，选中仓库根目录的 `package.json`，确定以安装。

也可以将仓库内容放在工程的 `Packages/com.ayathmi.elements-plus-for-unity`下。

## 预览组件

通过`.unitypackage`安装时，运行时资源位于`Assets/com.ayathmi.elements-plus-for-unity`，示例在其中的`Samples`目录。

通过 Git 或源码安装时，控件位于`Packages/com.ayathmi.elements-plus-for-unity`，可在 Package Manager 的 **Samples** 页导入所需示例。

| 示例 | 内容 |
| --- | --- |
| Component Gallery | 通用控件、布局、表单、导航与选择 |
| Picker Gallery | 日期、时间、颜色及区间选择 |
| Collection Gallery | 表格、树、穿梭框和虚拟列表 |
| Overlay Gallery | 对话框、抽屉、弹出层、消息和媒体 |
| Utility Gallery | 引导、水印、折叠面板和轮播 |

## 在界面中使用

引用`Runtime`下的UXML模板，或在已加载对应USS的根元素中直接放置`ElementPlus.UI`控件。

- 表单内使用带字段名的`ElFormItem`，设置`Required`或提供验证函数，由 `ElForm.Submit()` 提交。
- 在`ElSelect`中声明`ElOption`，或调用`SetOptions`。对于需要回收渲染行的列表，使用`ElSelectV2`。级联组选用`ElCascaderPanel`。
- 通过运行时API提供图片加载、文件选择和上传传输回调。

## 引用

[Element Plus](https://github.com/element-plus/element-plus)

## 许可证

[MIT](LICENSE.md)
