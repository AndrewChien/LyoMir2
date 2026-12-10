using Silk.NET.OpenAL;

namespace MirClient.Audio;

internal readonly record struct AudioPcmData(BufferFormat Format, int SampleRate, byte[] Data);
