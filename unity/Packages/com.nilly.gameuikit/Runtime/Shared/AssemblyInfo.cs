using Unity.Properties;

// Makes the property bags for the bindable types of this assembly at compile time, so UI Toolkit data
// binding does not depend on reflection (which an IL2CPP player does not have).
[assembly: GeneratePropertyBagsForAssembly]
