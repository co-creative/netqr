# Install

The library is a single NuGet package, [Net.Code.EpcQr](https://www.nuget.org/packages/Net.Code.EpcQr). It targets .NET 10 and later.

Pick the way your project manages packages:

```bash tab=".NET CLI"
dotnet add package Net.Code.EpcQr
```

```xml tab="PackageReference"
<ItemGroup>
  <PackageReference Include="Net.Code.EpcQr" Version="{{version}}" />
</ItemGroup>
```

```xml tab="Central package management"
<!-- Directory.Packages.props -->
<ItemGroup>
  <PackageVersion Include="Net.Code.EpcQr" Version="{{version}}" />
</ItemGroup>

<!-- In the project file -->
<ItemGroup>
  <PackageReference Include="Net.Code.EpcQr" />
</ItemGroup>
```
