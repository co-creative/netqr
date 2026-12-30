# Install

The library is a single NuGet package, [Net.Code.Qr](https://www.nuget.org/packages/Net.Code.Qr). It targets .NET 10 and later.

Pick the way your project manages packages:

```bash tab=".NET CLI"
dotnet add package Net.Code.Qr
```

```xml tab="PackageReference"
<ItemGroup>
  <PackageReference Include="Net.Code.Qr" Version="{{version}}" />
</ItemGroup>
```

```xml tab="Central package management"
<!-- Directory.Packages.props -->
<ItemGroup>
  <PackageVersion Include="Net.Code.Qr" Version="{{version}}" />
</ItemGroup>

<!-- In the project file -->
<ItemGroup>
  <PackageReference Include="Net.Code.Qr" />
</ItemGroup>
```
