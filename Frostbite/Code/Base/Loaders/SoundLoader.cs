namespace Frostbite;

/// <summary>Loads Frostbite NewWave sound banks (0xB2C465F6) into playable s&amp;box SoundFiles.</summary>
internal sealed class SoundLoader( NativeAsset bankResource ) : ResourceLoader<GameMount>
{
	protected override object Load()
	{
		var decoded = AudioResource.TryDecodeBank( Host.Data, bankResource );
		if ( decoded is null ) return null;

		if ( decoded.OpusPackets is { Count: > 0 } )
		{
			return SoundFile.FromOpusPackets( Path, decoded.Channels, decoded.OpusPackets, decoded.SampleRate );
		}

		if ( decoded.Pcm16LittleEndian is { Length: > 0 } )
		{
			return SoundFile.FromPcm( Path, decoded.Pcm16LittleEndian, new SoundFile.PcmOptions
			{
				Rate = (uint)decoded.SampleRate,
				Bits = 16,
				Channels = decoded.Channels
			} );
		}

		return null;
	}
}
