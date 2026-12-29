# BunnyTail.EmbeddedBuildProperty

[![NuGet](https://img.shields.io/nuget/v/BunnyTail.EmbeddedBuildProperty.svg)](https://www.nuget.org/packages/BunnyTail.EmbeddedBuildProperty)

## What is this?

Generate consts class to get build options.

## Usage

### Project

```xml
  <PropertyGroup>
    <EmbeddedFlavor>Development</EmbeddedFlavor>
    <EmbeddedSecretKey></EmbeddedSecretKey>
  </PropertyGroup>

  <Import Project="..\.UserEmbeddedProperty.props" Condition="Exists('..\.UserEmbeddedProperty.props')" />

  <PropertyGroup>
    <EmbeddedPropertyValues>
      Flavor=string:$(EmbeddedFlavor),
      SecretKey=string:$(EmbeddedSecretKey)
    </EmbeddedPropertyValues>
  </PropertyGroup>
```

- Write one entry `Name=Type:Value` per line, and end each line with `,` except the last
- The types are `string`, `bool`, `char`, integer types, `float`, `double` and `decimal`
- The values are written to the assembly as plain text. Do not use them for values that must be kept secret

### Source

```cs
Console.WriteLine($"Flavor: {EmbeddedProperty.Flavor}");
Console.WriteLine($"SecretKey: {EmbeddedProperty.SecretKey}");
```

### Build

```
dotnet build Example.csproj /p:EmbeddedFlavor=Production /p:EmbeddedSecretKey=xxxx
```
