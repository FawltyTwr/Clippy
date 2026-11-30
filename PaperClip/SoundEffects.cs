using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace PaperClip
{
    /// <summary>
    /// Generates authentic retro sound effects purely in memory with zero external audio asset
    /// dependencies and plays them polyphonically via Win32 winmm waveOut so rapid overlapping
    /// pops, splats, fireworks, and confetti bursts never cut each other off.
    /// </summary>
    internal sealed class SoundEffects : IDisposable
    {
        private const uint WaveMapper = 0xFFFFFFFF;
        private const uint CallbackNull = 0x00000000;
        private const uint WhdrDone = 0x00000001;
        private const int MaxConcurrentVoices = 12;

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct WAVEFORMATEX
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WAVEHDR
        {
            public IntPtr lpData;
            public uint dwBufferLength;
            public uint dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags;
            public uint dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        [DllImport("winmm.dll")]
        private static extern uint waveOutOpen(
            out IntPtr hWaveOut,
            uint uDeviceID,
            ref WAVEFORMATEX lpFormat,
            IntPtr dwCallback,
            IntPtr dwInstance,
            uint fdwOpen);

        [DllImport("winmm.dll")]
        private static extern uint waveOutPrepareHeader(IntPtr hWaveOut, IntPtr lpWaveOutHdr, uint uSize);

        [DllImport("winmm.dll")]
        private static extern uint waveOutWrite(IntPtr hWaveOut, IntPtr lpWaveOutHdr, uint uSize);

        [DllImport("winmm.dll")]
        private static extern uint waveOutUnprepareHeader(IntPtr hWaveOut, IntPtr lpWaveOutHdr, uint uSize);

        [DllImport("winmm.dll")]
        private static extern uint waveOutReset(IntPtr hWaveOut);

        [DllImport("winmm.dll")]
        private static extern uint waveOutClose(IntPtr hWaveOut);

        private sealed class ActiveVoice
        {
            public IntPtr WaveOutHandle;
            public IntPtr HeaderPtr;
            public GCHandle PcmPin;
        }

        private readonly object _voiceLock = new object();
        private readonly List<ActiveVoice> _activeVoices = new List<ActiveVoice>(MaxConcurrentVoices);

        private readonly byte[] _glassTapWav;
        private readonly byte[] _bubblePopWav;
        private readonly byte[] _boingWav;
        private readonly byte[] _bsodCrashWav;
        private readonly byte[] _snoreWav;
        private readonly byte[] _hopWav;
        private readonly byte[] _sprayRattleWav;
        private readonly byte[] _sprayHissWav;
        private readonly byte[] _laserPewWav;
        private readonly byte[] _asteroidBoomWav;
        private readonly byte[] _dialUpHandshakeWav;
        private readonly byte[] _dialUpDropBusyWav;
        private readonly byte[] _crtDegaussWav;
        private readonly byte[] _solitaireBounceWav;
        private readonly byte[] _hddDefragTickWav;
        private readonly byte[] _fireworkWhooshWav;
        private readonly byte[] _fireworkBoomWav;
        private readonly byte[] _fireworkFountainWav;
        private readonly byte[] _glassCrackWav;
        private readonly byte[] _glassShatterFallWav;
        private readonly byte[] _fogBreathWav;
        private readonly byte[] _metallicSlipWav;
        private readonly byte[] _markerScribbleWav;
        private readonly byte[] _rubberStampWav;
        private readonly byte[] _bicycleBellWav;
        private readonly byte[] _glassSqueakWav;
        private readonly byte[] _fuseSizzleWav;
        private readonly byte[] _paintballPopWav;
        private readonly byte[] _paintballSplatWav;
        private readonly byte[] _confettiPopWav;
        private readonly byte[] _patheticKazooWav;
        private readonly byte[] _snowGlobeJingleWav;
        private readonly byte[] _electricSparksWav;
        private readonly byte[] _terminatorDrumsWav;
        private readonly byte[] _laserClickWav;
        private readonly byte[] _laserEyeFlashWav;
        private readonly byte[] _lighterFlickWav;
        private readonly byte[] _fireCrackleWav;
        private readonly byte[] _inkSplotchWav;
        private readonly byte[] _eraserScrubWav;
        private readonly byte[] _sneakerStepWav;
        private readonly byte[] _volumeChirpWav;
        private readonly byte[] _puzzleSlideWav;
        private readonly byte[] _jigsawSnapWav;
        private readonly byte[] _flySwatSmackWav;
        private readonly byte[] _dotMatrixPrintWav;
        private readonly byte[] _rimshotWav;
        private readonly byte[] _discoBeatWav;
        private readonly byte[] _wizardCastWav;
        private readonly byte[] _iceFreezeWav;
        private readonly byte[] _bubblePopMagicWav;
        private readonly byte[] _frogRibbitWav;
        private readonly byte[] _thunderBoomWav;
        private readonly byte[] _dartThrowWav;
        private readonly byte[] _dartThunkWav;
        private readonly byte[] _peashooterPuffWav;
        private readonly byte[] _balloonPopWav;
        private readonly byte[] _flamethrowerRoarWav;
        private readonly byte[] _ufoThereminWav;
        private readonly byte[] _underwaterBubblesWav;
        private readonly byte[] _arcadeClawJingleWav;
        private readonly byte[] _leafBlowerRoarWav;
        private bool _disposed;

        public bool IsMuted { get; set; }
        public bool IsSystemInactive { get; set; }

        public SoundEffects()
        {
            _glassTapWav = BuildGlassTapWav();
            _bubblePopWav = BuildBubblePopWav();
            _boingWav = BuildSpringBoingWav();
            _bsodCrashWav = BuildBsodCrashWav();
            _snoreWav = BuildCartoonSnoreWav();
            _hopWav = BuildHopWhooshWav();
            _sprayRattleWav = BuildSprayCanRattleWav();
            _sprayHissWav = BuildSprayHissWav();
            _laserPewWav = BuildRetroLaserPewWav();
            _asteroidBoomWav = BuildRetroAsteroidBoomWav();
            _dialUpHandshakeWav = BuildDialUpHandshakeWav();
            _dialUpDropBusyWav = BuildDialUpDisconnectBusyWav();
            _crtDegaussWav = BuildCrtDegaussWav();
            _solitaireBounceWav = BuildSolitaireBounceWav();
            _hddDefragTickWav = BuildHddDefragTickWav();
            _fireworkWhooshWav = BuildFireworkWhooshWav();
            _fireworkBoomWav = BuildFireworkBoomWav();
            _fireworkFountainWav = BuildFireworkFountainWav();
            _glassCrackWav = BuildGlassCrackWav();
            _glassShatterFallWav = BuildGlassShatterFallWav();
            _fogBreathWav = BuildFogBreathWav();
            _metallicSlipWav = BuildMetallicSlipScreechWav();
            _markerScribbleWav = BuildMarkerScribbleWav();
            _rubberStampWav = BuildRubberStampWav();
            _bicycleBellWav = BuildBicycleBellWav();
            _glassSqueakWav = BuildGlassFingerSqueakWav();
            _fuseSizzleWav = BuildFuseSizzleWav();
            _paintballPopWav = BuildPaintballPopWav();
            _paintballSplatWav = BuildPaintballSplatWav();
            _confettiPopWav = BuildConfettiCannonPopWav();
            _patheticKazooWav = BuildPatheticKazooWav();
            _snowGlobeJingleWav = BuildSnowGlobeJingleWav();
            _electricSparksWav = BuildElectricShortCircuitWav();
            _terminatorDrumsWav = BuildTerminatorDrumBeatWav();
            _laserClickWav = BuildLaserClickWav();
            _laserEyeFlashWav = BuildLaserEyeFlashWav();
            _lighterFlickWav = BuildLighterFlickWav();
            _fireCrackleWav = BuildFireCrackleWav();
            _inkSplotchWav = BuildInkDripSplotchWav();
            _eraserScrubWav = BuildEraserScrubWav();
            _sneakerStepWav = BuildSneakerStepWav();
            _volumeChirpWav = BuildVolumeChirpWav();
            _puzzleSlideWav = BuildPuzzleSlideWav();
            _jigsawSnapWav = BuildJigsawSnapWav();
            _flySwatSmackWav = BuildFlySwatSmackWav();
            _dotMatrixPrintWav = BuildDotMatrixPrintWav();
            _rimshotWav = BuildRimshotBaDumTssWav();
            _discoBeatWav = BuildDiscoPartyLoopWav();
            _wizardCastWav = BuildWizardWandCastWav();
            _iceFreezeWav = BuildIceFreezeCrackleWav();
            _bubblePopMagicWav = BuildBubblePopMagicWav();
            _frogRibbitWav = BuildFrogRibbitWav();
            _thunderBoomWav = BuildThunderBoomWav();
            _dartThrowWav = BuildDartThrowWav();
            _dartThunkWav = BuildDartThunkWav();
            _peashooterPuffWav = BuildPeashooterPuffWav();
            _balloonPopWav = BuildBalloonPopWav();
            _flamethrowerRoarWav = BuildFlamethrowerRoarWav();
            _ufoThereminWav = BuildUfoThereminWav();
            _underwaterBubblesWav = BuildUnderwaterBubblesWav();
            _arcadeClawJingleWav = BuildArcadeClawJingleWav();
            _leafBlowerRoarWav = BuildLeafBlowerRoarWav();
        }

        public void PlayGlassTap() => PlayPolyphonic(_glassTapWav);
        public void PlayBubblePop() => PlayPolyphonic(_bubblePopWav);
        public void PlayEntranceBoing() => PlayPolyphonic(_boingWav);
        public void PlayBsodCrash() => PlayPolyphonic(_bsodCrashWav);
        public void PlaySnoreWhistle() => PlayPolyphonic(_snoreWav);
        public void PlayHopWhoosh() => PlayPolyphonic(_hopWav);
        public void PlaySprayCanRattle() => PlayPolyphonic(_sprayRattleWav);
        public void PlaySprayHiss() => PlayPolyphonic(_sprayHissWav);
        public void PlayRetroLaserPew() => PlayPolyphonic(_laserPewWav);
        public void PlayRetroAsteroidBoom() => PlayPolyphonic(_asteroidBoomWav);
        public void PlayDialUpHandshake() => PlayPolyphonic(_dialUpHandshakeWav);
        public void PlayDialUpDisconnectBusy() => PlayPolyphonic(_dialUpDropBusyWav);
        public void PlayCrtDegauss() => PlayPolyphonic(_crtDegaussWav);
        public void PlaySolitaireBounce() => PlayPolyphonic(_solitaireBounceWav);
        public void PlayHddDefragTick() => PlayPolyphonic(_hddDefragTickWav);
        public void PlayFireworkWhoosh() => PlayPolyphonic(_fireworkWhooshWav);
        public void PlayFireworkBoom() => PlayPolyphonic(_fireworkBoomWav);
        public void PlayFireworkFountainCrackle() => PlayPolyphonic(_fireworkFountainWav);
        public void PlayGlassCrack() => PlayPolyphonic(_glassCrackWav);
        public void PlayGlassShatterFall() => PlayPolyphonic(_glassShatterFallWav);
        public void PlayFogBreath() => PlayPolyphonic(_fogBreathWav);
        public void PlayMetallicSlipScreech() => PlayPolyphonic(_metallicSlipWav);
        public void PlayMarkerScribble() => PlayPolyphonic(_markerScribbleWav);
        public void PlayRubberStampThud() => PlayPolyphonic(_rubberStampWav);
        public void PlayBicycleBell() => PlayPolyphonic(_bicycleBellWav);
        public void PlayGlassFingerSqueak() => PlayPolyphonic(_glassSqueakWav);
        public void PlayFuseSizzle() => PlayPolyphonic(_fuseSizzleWav);
        public void PlayPaintballPop() => PlayPolyphonic(_paintballPopWav);
        public void PlayPaintballSplat() => PlayPolyphonic(_paintballSplatWav);
        public void PlayConfettiCannonPop() => PlayPolyphonic(_confettiPopWav);
        public void PlayPatheticKazoo() => PlayPolyphonic(_patheticKazooWav);
        public void PlaySnowGlobeJingle() => PlayPolyphonic(_snowGlobeJingleWav);
        public void PlayElectricShortCircuit() => PlayPolyphonic(_electricSparksWav);
        public void PlayTerminatorDrumBeat() => PlayPolyphonic(_terminatorDrumsWav);
        public void PlayLaserClick() => PlayPolyphonic(_laserClickWav);
        public void PlayLaserEyeFlash() => PlayPolyphonic(_laserEyeFlashWav);
        public void PlayLighterFlick() => PlayPolyphonic(_lighterFlickWav);
        public void PlayFireCrackle() => PlayPolyphonic(_fireCrackleWav);
        public void PlayInkDripSplotch() => PlayPolyphonic(_inkSplotchWav);
        public void PlayEraserScrub() => PlayPolyphonic(_eraserScrubWav);
        public void PlaySneakerStep() => PlayPolyphonic(_sneakerStepWav);
        public void PlayVolumeChirp() => PlayPolyphonic(_volumeChirpWav);
        public void PlayPuzzleSlide() => PlayPolyphonic(_puzzleSlideWav);
        public void PlayJigsawSnap() => PlayPolyphonic(_jigsawSnapWav);
        public void PlayFlySwatSmack() => PlayPolyphonic(_flySwatSmackWav);
        public void PlayDotMatrixPrint() => PlayPolyphonic(_dotMatrixPrintWav);
        public void PlayRimshotBaDumTss() => PlayPolyphonic(_rimshotWav);
        public void PlayDiscoPartyLoop() => PlayPolyphonic(_discoBeatWav);
        public void PlayWizardWandCast() => PlayPolyphonic(_wizardCastWav);
        public void PlayIceFreezeCrackle() => PlayPolyphonic(_iceFreezeWav);
        public void PlayBubblePopMagic() => PlayPolyphonic(_bubblePopMagicWav);
        public void PlayFrogRibbit() => PlayPolyphonic(_frogRibbitWav);
        public void PlayThunderBoom() => PlayPolyphonic(_thunderBoomWav);
        public void PlayDartThrow() => PlayPolyphonic(_dartThrowWav);
        public void PlayDartThunk() => PlayPolyphonic(_dartThunkWav);
        public void PlayPeashooterPuff() => PlayPolyphonic(_peashooterPuffWav);
        public void PlayBalloonPop() => PlayPolyphonic(_balloonPopWav);
        public void PlayFlamethrowerRoar() => PlayPolyphonic(_flamethrowerRoarWav);
        public void PlayUfoTheremin() => PlayPolyphonic(_ufoThereminWav);
        public void PlayUnderwaterBubbles() => PlayPolyphonic(_underwaterBubblesWav);
        public void PlayArcadeClawJingle() => PlayPolyphonic(_arcadeClawJingleWav);
        public void PlayLeafBlowerRoar() => PlayPolyphonic(_leafBlowerRoarWav);
        public void PlayWav(byte[] wavBytes) => PlayPolyphonic(wavBytes);

        public void StopAll()
        {
            lock (_voiceLock)
            {
                for (int i = _activeVoices.Count - 1; i >= 0; i--)
                {
                    CloseAndReleaseVoice(_activeVoices[i], resetFirst: true);
                }
                _activeVoices.Clear();
            }
        }

        private void PlayPolyphonic(byte[] wavBytes)
        {
            if (IsMuted || IsSystemInactive || _disposed || wavBytes.Length <= 44)
            {
                return;
            }

            lock (_voiceLock)
            {
                if (_disposed)
                {
                    return;
                }

                // Reclaim any finished waveOut voices first
                for (int i = _activeVoices.Count - 1; i >= 0; i--)
                {
                    ActiveVoice v = _activeVoices[i];
                    WAVEHDR hdr = Marshal.PtrToStructure<WAVEHDR>(v.HeaderPtr);
                    if ((hdr.dwFlags & WhdrDone) != 0)
                    {
                        CloseAndReleaseVoice(v, resetFirst: false);
                        _activeVoices.RemoveAt(i);
                    }
                }

                // Cap simultaneous voices so even frantic bursts stay lightweight
                while (_activeVoices.Count >= MaxConcurrentVoices)
                {
                    CloseAndReleaseVoice(_activeVoices[0], resetFirst: true);
                    _activeVoices.RemoveAt(0);
                }

                WAVEFORMATEX fmt = new WAVEFORMATEX
                {
                    wFormatTag = 1, // PCM
                    nChannels = 1,
                    nSamplesPerSec = 44100,
                    wBitsPerSample = 16,
                    nBlockAlign = 2,
                    nAvgBytesPerSec = 44100 * 2,
                    cbSize = 0
                };

                if (waveOutOpen(out IntPtr hWaveOut, WaveMapper, ref fmt, IntPtr.Zero, IntPtr.Zero, CallbackNull) != 0)
                {
                    return;
                }

                GCHandle pin = GCHandle.Alloc(wavBytes, GCHandleType.Pinned);
                IntPtr headerPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WAVEHDR>());
                WAVEHDR waveHdr = new WAVEHDR
                {
                    lpData = Marshal.UnsafeAddrOfPinnedArrayElement(wavBytes, 44),
                    dwBufferLength = (uint)(wavBytes.Length - 44),
                    dwFlags = 0,
                    dwLoops = 0
                };
                Marshal.StructureToPtr(waveHdr, headerPtr, fDeleteOld: false);

                uint hdrSize = (uint)Marshal.SizeOf<WAVEHDR>();
                if (waveOutPrepareHeader(hWaveOut, headerPtr, hdrSize) != 0 ||
                    waveOutWrite(hWaveOut, headerPtr, hdrSize) != 0)
                {
                    waveOutUnprepareHeader(hWaveOut, headerPtr, hdrSize);
                    waveOutClose(hWaveOut);
                    Marshal.FreeHGlobal(headerPtr);
                    pin.Free();
                    return;
                }

                _activeVoices.Add(new ActiveVoice
                {
                    WaveOutHandle = hWaveOut,
                    HeaderPtr = headerPtr,
                    PcmPin = pin
                });
            }
        }

        private static void CloseAndReleaseVoice(ActiveVoice voice, bool resetFirst)
        {
            uint hdrSize = (uint)Marshal.SizeOf<WAVEHDR>();
            if (resetFirst)
            {
                waveOutReset(voice.WaveOutHandle);
            }
            waveOutUnprepareHeader(voice.WaveOutHandle, voice.HeaderPtr, hdrSize);
            waveOutClose(voice.WaveOutHandle);
            Marshal.FreeHGlobal(voice.HeaderPtr);
            if (voice.PcmPin.IsAllocated)
            {
                voice.PcmPin.Free();
            }
        }

        private static byte[] BuildGlassTapWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.075;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;

                // Crisp steel-wire-on-glass modal resonances + tiny hard contact click
                double click = Math.Exp(-t * 520.0) * Math.Sin(2.0 * Math.PI * 3900.0 * t) * 0.45;
                double mode1 = Math.Exp(-t * 58.0) * Math.Sin(2.0 * Math.PI * 1920.0 * t) * 0.42;
                double mode2 = Math.Exp(-t * 85.0) * Math.Sin(2.0 * Math.PI * 3280.0 * t) * 0.30;
                double mode3 = Math.Exp(-t * 130.0) * Math.Sin(2.0 * Math.PI * 5140.0 * t) * 0.18;
                double thud = Math.Exp(-t * 140.0) * Math.Sin(2.0 * Math.PI * 520.0 * t) * 0.22;

                double value = (click + mode1 + mode2 + mode3 + thud) * 0.55;
                samples[i] = ClampSample(value);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildBubblePopWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.065;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            double phase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double progress = t / durationSeconds;

                // Upward pitch sweep for classic cartoon tooltip pop
                double freq = 360.0 + 540.0 * progress * progress;
                phase += 2.0 * Math.PI * freq / sampleRate;

                double envelope = Math.Sin(Math.PI * progress) * Math.Exp(-t * 18.0);
                double value = Math.Sin(phase) * envelope * 0.28;
                samples[i] = ClampSample(value);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildSpringBoingWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.22;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            double phase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double freq = 260.0 + 180.0 * (1.0 - Math.Exp(-t * 14.0)) + 35.0 * Math.Sin(2.0 * Math.PI * 26.0 * t);
                phase += 2.0 * Math.PI * freq / sampleRate;

                double envelope = Math.Exp(-t * 11.0);
                double value = (Math.Sin(phase) * 0.7 + Math.Sin(phase * 2.0) * 0.3) * envelope * 0.22;
                samples[i] = ClampSample(value);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        internal static short ClampSample(double normalized)
        {
            double clamped = Math.Max(-1.0, Math.Min(1.0, normalized));
            return (short)(clamped * 32000.0);
        }

        internal static byte[] EncodePcm16MonoWav(short[] samples, int sampleRate)
        {
            int dataByteCount = samples.Length * sizeof(short);
            using MemoryStream ms = new MemoryStream(44 + dataByteCount);
            using BinaryWriter writer = new BinaryWriter(ms);

            // RIFF header
            writer.Write(new char[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + dataByteCount);
            writer.Write(new char[] { 'W', 'A', 'V', 'E' });

            // fmt subchunk
            writer.Write(new char[] { 'f', 'm', 't', ' ' });
            writer.Write(16); // Subchunk1Size for PCM
            writer.Write((short)1); // AudioFormat = PCM
            writer.Write((short)1); // NumChannels = Mono
            writer.Write(sampleRate);
            writer.Write(sampleRate * sizeof(short)); // ByteRate
            writer.Write((short)sizeof(short)); // BlockAlign
            writer.Write((short)16); // BitsPerSample

            // data subchunk
            writer.Write(new char[] { 'd', 'a', 't', 'a' });
            writer.Write(dataByteCount);
            for (int i = 0; i < samples.Length; i++)
            {
                writer.Write(samples[i]);
            }

            writer.Flush();
            return ms.ToArray();
        }

        private static byte[] BuildBsodCrashWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.42;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;

                // Dramatic retro Windows error chord + brief digital glitch buzz
                double chord =
                    Math.Sin(2.0 * Math.PI * 185.0 * t) * 0.35 +
                    Math.Sin(2.0 * Math.PI * 261.6 * t) * 0.30 +
                    Math.Sin(2.0 * Math.PI * 311.1 * t) * 0.25;

                double buzz = Math.Sign(Math.Sin(2.0 * Math.PI * 92.5 * t)) * 0.18;
                double envelope = t < 0.14 ? 1.0 : Math.Exp(-(t - 0.14) * 9.5);
                samples[i] = ClampSample((chord + buzz) * envelope * 0.55);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildCartoonSnoreWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.78;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            double whistlePhase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double val = 0.0;

                if (t < 0.30)
                {
                    // Soft cartoon low metallic purr-snore inhale ("hhrrrrk")
                    double env = Math.Sin(Math.PI * (t / 0.30));
                    double rattle = 0.5 + 0.5 * Math.Sin(2.0 * Math.PI * 26.0 * t);
                    val = (Math.Sin(2.0 * Math.PI * 96.0 * t) * 0.6 + Math.Sin(2.0 * Math.PI * 192.0 * t) * 0.4) * rattle * env * 0.22;
                }
                else if (t >= 0.38)
                {
                    // Cute high cartoon exhale whistle ("pheeewww")
                    double wt = (t - 0.38) / 0.40;
                    double env = Math.Sin(Math.PI * wt);
                    double freq = 920.0 + 260.0 * Math.Sin(Math.PI * wt) - 180.0 * wt;
                    whistlePhase += 2.0 * Math.PI * freq / sampleRate;
                    val = Math.Sin(whistlePhase) * env * 0.16;
                }

                samples[i] = ClampSample(val);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildHopWhooshWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.18;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            double phase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;
                double freq = 310.0 + 620.0 * Math.Sin(Math.PI * p * 0.85);
                phase += 2.0 * Math.PI * freq / sampleRate;
                double env = Math.Sin(Math.PI * p);
                samples[i] = ClampSample(Math.Sin(phase) * env * 0.24);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildSprayCanRattleWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.28;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(1997);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Two crisp metallic ball-bearing clacks inside tin can ("chka-chka!")
                double hit1 = t >= 0.02 ? Math.Exp(-(t - 0.02) * 85.0) * Math.Sin(2.0 * Math.PI * 2450.0 * t) : 0.0;
                double hit2 = t >= 0.14 ? Math.Exp(-(t - 0.14) * 80.0) * Math.Sin(2.0 * Math.PI * 2720.0 * t) : 0.0;
                double noise = (rng.NextDouble() * 2.0 - 1.0) * (Math.Exp(-t * 14.0)) * 0.16;
                samples[i] = ClampSample((hit1 * 0.45 + hit2 * 0.48 + noise) * 0.55);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildSprayHissWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.22;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(2003);
            double prev = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;
                double white = rng.NextDouble() * 2.0 - 1.0;
                // Simple high-pass difference for crisp aerosol hiss
                double highPass = white - prev * 0.72;
                prev = white;
                double env = Math.Sin(Math.PI * p);
                samples[i] = ClampSample(highPass * env * 0.16);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildRetroLaserPewWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.065;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;
                double freq = 1280.0 * Math.Pow(0.18, p);
                phase += 2.0 * Math.PI * freq / sampleRate;
                double wave = Math.Sign(Math.Sin(phase)) * 0.5 + Math.Sin(phase) * 0.5;
                double env = 1.0 - p * 0.85;
                samples[i] = ClampSample(wave * env * 0.16);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildRetroAsteroidBoomWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.19;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(1979);
            double heldNoise = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Sample-and-hold low-bit arcade crunch explosion!
                if (i % 14 == 0)
                {
                    heldNoise = rng.NextDouble() * 2.0 - 1.0;
                }

                double env = Math.Exp(-t * 16.0);
                double sub = Math.Sin(2.0 * Math.PI * 82.0 * t) * 0.45;
                samples[i] = ClampSample((heldNoise * 0.65 + sub) * env * 0.28);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildDialUpHandshakeWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 2.65;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(1998);

            // 7-digit 0845-97 DTMF touch-tone pairs (lowGroupHz, highGroupHz)
            double[,] dtmfDigits =
            {
                { 941.0, 1336.0 }, // 0
                { 852.0, 1336.0 }, // 8
                { 770.0, 1209.0 }, // 4
                { 770.0, 1336.0 }, // 5
                { 697.0, 1209.0 }, // 1
                { 852.0, 1477.0 }, // 9
                { 852.0, 1209.0 }  // 7
            };

            double warblePhase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double val = 0.0;

                if (t < 0.63)
                {
                    // Rapid 7-digit DTMF touch-tone dialing
                    int slot = (int)(t / 0.09);
                    double localT = t - slot * 0.09;
                    if (slot < 7 && localT < 0.065)
                    {
                        double fLow = dtmfDigits[slot, 0];
                        double fHigh = dtmfDigits[slot, 1];
                        val = (Math.Sin(2.0 * Math.PI * fLow * t) + Math.Sin(2.0 * Math.PI * fHigh * t)) * 0.16;
                    }
                }
                else if (t >= 0.72 && t < 1.24)
                {
                    // 2100 Hz ITU-T V.25 ANSam answer tone with classic phase-reversal clicks!
                    double phaseFlip = ((int)((t - 0.72) / 0.18) % 2 == 0) ? 1.0 : -1.0;
                    val = phaseFlip * Math.Sin(2.0 * Math.PI * 2100.0 * t) * 0.20;
                }
                else if (t >= 1.24 && t < 1.88)
                {
                    // Iconic V.34 "BEEE-BOOO-BONG-BONG" dual-carrier negotiation warble!
                    int step = (int)((t - 1.24) / 0.085);
                    double f1 = (step % 2 == 0) ? 1650.0 : 1850.0;
                    double f2 = (step % 3 == 0) ? 980.0 : 1180.0;
                    warblePhase += 2.0 * Math.PI * f1 / sampleRate;
                    val = (Math.Sin(warblePhase) * 0.55 + Math.Sin(2.0 * Math.PI * f2 * t) * 0.45) * 0.21;
                }
                else if (t >= 1.88)
                {
                    // Classic 56k QAM modulated data-carrier screech ("KSHHHHH-SKREEEEE")
                    double fadeOut = t > 2.45 ? Math.Max(0.0, (durationSeconds - t) / 0.20) : 1.0;
                    double noise = rng.NextDouble() * 2.0 - 1.0;
                    double carrier = Math.Sin(2.0 * Math.PI * 2420.0 * t + Math.Sin(2.0 * Math.PI * 620.0 * t) * 2.4);
                    val = (carrier * 0.58 + noise * 0.42) * fadeOut * 0.18;
                }

                samples[i] = ClampSample(val);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildDialUpDisconnectBusyWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 1.32;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double val = 0.0;

                if (t < 0.06)
                {
                    // Heavy plastic kitchen landline handset pickup clack!
                    val = Math.Exp(-t * 110.0) * (Math.Sin(2.0 * Math.PI * 1150.0 * t) * 0.6 + Math.Sin(2.0 * Math.PI * 340.0 * t) * 0.4) * 0.45;
                }
                else
                {
                    // Three classic 480Hz + 620Hz telephone busy-signal beeps ("BEEP - BEEP - BEEP")
                    double bt = t - 0.10;
                    if (bt >= 0.0)
                    {
                        double cycle = bt % 0.40;
                        if (cycle < 0.22)
                        {
                            val = (Math.Sin(2.0 * Math.PI * 480.0 * t) + Math.Sin(2.0 * Math.PI * 620.0 * t)) * 0.15;
                        }
                    }
                }

                samples[i] = ClampSample(val);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildCrtDegaussWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 1.55;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;

                // 1. Heavy knife-switch & relay contact THUNK at t=0
                double relayThunk = Math.Exp(-t * 95.0) *
                                    (Math.Sin(2.0 * Math.PI * 145.0 * t) * 0.65 + Math.Sin(2.0 * Math.PI * 1820.0 * t) * 0.35);

                // 2. Saturated 50/60Hz CRT degaussing coil electromagnetic "BZZZZT-BOOOOING-hummm"
                double coilEnv = t < 0.03 ? (t / 0.03) : Math.Exp(-(t - 0.03) * 2.65);
                double rawHum =
                    Math.Sin(2.0 * Math.PI * 55.0 * t) * 0.60 +
                    Math.Sin(2.0 * Math.PI * 110.0 * t) * 0.42 +
                    Math.Sin(2.0 * Math.PI * 165.0 * t) * 0.28 +
                    Math.Sin(2.0 * Math.PI * 275.0 * t) * 0.16;
                double saturatedBuzz = Math.Tanh(rawHum * 2.4 * coilEnv) * coilEnv;

                // 3. Aperture-grille / shadow-mask steel spring twang ("boooing")
                double maskTwang = Math.Exp(-t * 3.8) * Math.Sin(2.0 * Math.PI * (124.0 + 6.0 * Math.Sin(2.0 * Math.PI * 9.0 * t)) * t) * 0.24;

                samples[i] = ClampSample((relayThunk * 0.55 + saturatedBuzz * 0.52 + maskTwang) * 0.58);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildSolitaireBounceWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.05;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Crisp playing-card snap bounce
                double env = Math.Exp(-t * 115.0);
                double tone = Math.Sin(2.0 * Math.PI * 780.0 * t) * 0.55 + Math.Sin(2.0 * Math.PI * 1640.0 * t) * 0.45;
                samples[i] = ClampSample(tone * env * 0.22);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildHddDefragTickWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.075;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(98);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Classic 1998 IDE hard-drive actuator double micro-seek ("tk-krk")
                double seek1 = Math.Exp(-t * 260.0) * (Math.Sin(2.0 * Math.PI * 1350.0 * t) + (rng.NextDouble() - 0.5));
                double seek2 = t >= 0.032
                    ? Math.Exp(-(t - 0.032) * 240.0) * (Math.Sin(2.0 * Math.PI * 1680.0 * t) + (rng.NextDouble() - 0.5))
                    : 0.0;
                samples[i] = ClampSample((seek1 + seek2 * 0.85) * 0.16);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildFireworkWhooshWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.44;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(1605);
            double whistlePhase = 0.0;
            double prev = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;

                // Rising bottle-rocket whistle + bright propellant hiss
                double freq = 680.0 + 1850.0 * Math.Pow(p, 1.45);
                whistlePhase += 2.0 * Math.PI * freq / sampleRate;
                double whistle = Math.Sin(whistlePhase) * 0.35;

                double white = rng.NextDouble() * 2.0 - 1.0;
                double hiss = (white - prev * 0.65) * 0.48;
                prev = white;

                double env = Math.Sin(Math.PI * Math.Min(1.0, p * 1.08)) * Math.Exp(-p * 0.9);
                samples[i] = ClampSample((whistle + hiss) * env * 0.36);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildFireworkBoomWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.52;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(1999);
            double lowPass = 0.0;
            double subPhase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;

                // Deep aerial shell mortar boom + glittering starburst crackle tail
                double subFreq = 86.0 * Math.Exp(-t * 5.2) + 34.0;
                subPhase += 2.0 * Math.PI * subFreq / sampleRate;
                double thump = Math.Sin(subPhase) * Math.Exp(-t * 7.5) * 0.72;

                double white = rng.NextDouble() * 2.0 - 1.0;
                lowPass = lowPass * 0.84 + white * 0.16;
                double blastNoise = lowPass * Math.Exp(-t * 6.0) * 0.65;

                // Crisp starburst crackle pops in the tail
                double crackle = (t > 0.06 && rng.NextDouble() < 0.008) ? (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 3.8) * 0.55 : 0.0;

                samples[i] = ClampSample((thump + blastNoise + crackle) * 0.58);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildFireworkFountainWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.36;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(2026);
            double prev = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;
                double white = rng.NextDouble() * 2.0 - 1.0;
                double hiss = (white - prev * 0.76) * 0.38;
                prev = white;

                double pop = (rng.NextDouble() < 0.012) ? (rng.NextDouble() * 2.0 - 1.0) * 0.55 : 0.0;
                double env = Math.Sin(Math.PI * p);
                samples[i] = ClampSample((hiss + pop) * env * 0.24);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildGlassCrackWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.34;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(404);
            double prev = 0.0;

            // Sharp multi-impulse fracture snaps ("krrrk-CRACK-tink!")
            double[] snapTimes = { 0.004, 0.036, 0.088, 0.145, 0.215 };
            double[] snapFreqs = { 4350.0, 5620.0, 3890.0, 6180.0, 4920.0 };

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double val = 0.0;

                for (int s = 0; s < snapTimes.Length; s++)
                {
                    double dt = t - snapTimes[s];
                    if (dt >= 0.0 && dt < 0.08)
                    {
                        double ring = Math.Exp(-dt * 95.0) * Math.Sin(2.0 * Math.PI * snapFreqs[s] * dt);
                        double snap = Math.Exp(-dt * 420.0) * (rng.NextDouble() * 2.0 - 1.0);
                        val += (ring * 0.36 + snap * 0.44);
                    }
                }

                double white = rng.NextDouble() * 2.0 - 1.0;
                double crisp = (white - prev * 0.80) * Math.Exp(-t * 14.0) * 0.22;
                prev = white;

                samples[i] = ClampSample((val + crisp) * 0.56);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildGlassShatterFallWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 1.15;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(199707);

            // Pre-generate 32 falling crystalline glass shard chimes
            const int shardCount = 32;
            double[] shardStarts = new double[shardCount];
            double[] shardFreqs = new double[shardCount];
            double[] shardAmps = new double[shardCount];
            for (int k = 0; k < shardCount; k++)
            {
                shardStarts[k] = 0.02 + Math.Pow(rng.NextDouble(), 1.35) * 0.88;
                shardFreqs[k] = 2800.0 + rng.NextDouble() * 4400.0;
                shardAmps[k] = 0.14 + rng.NextDouble() * 0.22;
            }

            double prev = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;

                // Heavy initial glass plate collapse burst
                double white = rng.NextDouble() * 2.0 - 1.0;
                double hp = white - prev * 0.72;
                prev = white;
                double crashBurst = hp * Math.Exp(-t * 8.5) * 0.58;
                double lowThud = Math.Sin(2.0 * Math.PI * 115.0 * t) * Math.Exp(-t * 22.0) * 0.35;

                // Cascading crystalline glass tinkles
                double chimes = 0.0;
                for (int k = 0; k < shardCount; k++)
                {
                    double dt = t - shardStarts[k];
                    if (dt >= 0.0 && dt < 0.14)
                    {
                        double f = shardFreqs[k];
                        chimes += Math.Exp(-dt * 42.0) * (Math.Sin(2.0 * Math.PI * f * dt) * 0.7 + Math.Sin(2.0 * Math.PI * f * 1.49 * dt) * 0.3) * shardAmps[k];
                    }
                }

                samples[i] = ClampSample((crashBurst + lowThud + chimes) * 0.55);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildFogBreathWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.68;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(9702);
            double lp1 = 0.0;
            double lp2 = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;
                double white = rng.NextDouble() * 2.0 - 1.0;

                // Soft band-shaped warm breath exhale onto cold monitor glass ("huuuuuuhhh")
                lp1 = lp1 * 0.72 + white * 0.28;
                lp2 = lp2 * 0.90 + lp1 * 0.10;
                double band = lp1 - lp2 * 0.65;
                double env = Math.Sin(Math.PI * Math.Pow(p, 0.72)) * (1.0 - p * 0.25);
                samples[i] = ClampSample(band * env * 0.42);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildMetallicSlipScreechWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.62;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;
                // Comical cartoon metallic slide-whistle slip ("skreeee-e-e-wooop!")
                double freq = 2150.0 * Math.Pow(0.18, p) + Math.Sin(2.0 * Math.PI * 24.0 * t) * 75.0 * (1.0 - p);
                phase += 2.0 * Math.PI * freq / sampleRate;
                double squeak = (Math.Sin(phase) * 0.70 + Math.Sin(phase * 2.02) * 0.30) * Math.Sin(Math.PI * p);
                samples[i] = ClampSample(squeak * 0.24);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildMarkerScribbleWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.22;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(19973);
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;
                // Crisp squeaky grease-pencil circle on glass ("sqwk-sqwk!")
                double freq = 1480.0 + 480.0 * Math.Sin(Math.PI * p * 2.5);
                phase += 2.0 * Math.PI * freq / sampleRate;
                double squeak = Math.Sin(phase) * 0.55 + (rng.NextDouble() * 2.0 - 1.0) * 0.25;
                double env = Math.Sin(Math.PI * p);
                samples[i] = ClampSample(squeak * env * 0.16);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildRubberStampWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.22;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(19984);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Heavy wooden/rubber office stamp "KA-THUNK!"
                double thud = Math.Sin(2.0 * Math.PI * (96.0 * Math.Exp(-t * 14.0) + 42.0) * t) * Math.Exp(-t * 24.0) * 0.78;
                double slap = (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 75.0) * 0.45;
                samples[i] = ClampSample((thud + slap) * 0.65);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildBicycleBellWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.48;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Classic double "BRRRING-BRRRING!" chrome bicycle bell
                double ring1 = t >= 0.0 ? Math.Exp(-t * 12.0) * (Math.Sin(2.0 * Math.PI * 2520.0 * t) * 0.6 + Math.Sin(2.0 * Math.PI * 3840.0 * t) * 0.4) : 0.0;
                double ring2 = t >= 0.17 ? Math.Exp(-(t - 0.17) * 10.0) * (Math.Sin(2.0 * Math.PI * 2560.0 * t) * 0.6 + Math.Sin(2.0 * Math.PI * 3910.0 * t) * 0.4) : 0.0;
                double tremolo = 0.75 + 0.25 * Math.Sin(2.0 * Math.PI * 28.0 * t);
                samples[i] = ClampSample((ring1 + ring2) * tremolo * 0.30);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildGlassFingerSqueakWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.11;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            double phase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double u = t / durationSeconds;
                // Rubbery wet-glass finger squeak: rapid chirp up & down with slight stick-slip vibrato
                double freq = 1950.0 + Math.Sin(Math.PI * u) * 920.0 + Math.Sin(2.0 * Math.PI * 52.0 * t) * 110.0;
                phase += (2.0 * Math.PI * freq) / sampleRate;
                double env = Math.Sin(Math.PI * u) * Math.Exp(-u * 1.15);
                double tone = Math.Sin(phase) * 0.72 + Math.Sin(phase * 2.0) * 0.24;
                samples[i] = ClampSample(tone * env * 0.26);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildFuseSizzleWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.26;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(19987);

            double prev = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double u = t / durationSeconds;
                double white = rng.NextDouble() * 2.0 - 1.0;
                // High-pass crackly hiss + tiny spark pops
                double hp = white - prev * 0.78;
                prev = white;
                double crackle = rng.NextDouble() < 0.012 ? (rng.NextDouble() * 2.0 - 1.0) * 1.4 : 0.0;
                double env = Math.Min(1.0, u * 6.0) * (1.0 - u * 0.65);
                samples[i] = ClampSample((hp * 0.42 + crackle * 0.55) * env * 0.22);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildPaintballPopWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.14;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(19991);

            double prev = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Iconic pneumatic CO2 marker "PFFT-THWACK!": snappy low-mid bolt thump + crisp air burst
                double thumpFreq = 260.0 * Math.Exp(-t * 28.0) + 75.0;
                double thump = Math.Sin(2.0 * Math.PI * thumpFreq * t) * Math.Exp(-t * 36.0) * 0.72;
                double white = rng.NextDouble() * 2.0 - 1.0;
                double airPuff = (white - prev * 0.65) * Math.Exp(-t * 26.0) * 0.55;
                prev = white;
                samples[i] = ClampSample((thump + airPuff) * 0.55);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildPaintballSplatWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.17;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(19992);

            double lp = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Juicy wet gelatin "SPLAT!" against monitor glass
                double impact = Math.Sin(2.0 * Math.PI * (185.0 * Math.Exp(-t * 18.0) + 52.0) * t) * Math.Exp(-t * 26.0) * 0.52;
                double white = rng.NextDouble() * 2.0 - 1.0;
                lp = lp * 0.68 + white * 0.32;
                double squelchFreq = 580.0 + Math.Sin(2.0 * Math.PI * 38.0 * t) * 240.0;
                double squelch = Math.Sin(2.0 * Math.PI * squelchFreq * t) * Math.Exp(-t * 18.0) * 0.28;
                double splash = lp * Math.Exp(-t * 20.0) * 0.65;
                samples[i] = ClampSample((impact + splash + squelch) * 0.60);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildConfettiCannonPopWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.34;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(19993);

            double prev = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Punchy pressurized party-cannon "THWOMP-CRACK!" + paper flutter burst
                double cannonBoom = Math.Sin(2.0 * Math.PI * (240.0 * Math.Exp(-t * 22.0) + 58.0) * t) * Math.Exp(-t * 18.0) * 0.85;
                double white = rng.NextDouble() * 2.0 - 1.0;
                double paperCrack = (white - prev * 0.45) * Math.Exp(-t * 11.0) * 0.58;
                prev = white;
                samples[i] = ClampSample((cannonBoom + paperCrack) * 0.62);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildPatheticKazooWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.88;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            double phase = 0.0;
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double u = t / durationSeconds;
                // Hilariously sad, wobbly nasal party-horn / kazoo: starts upbeat then droops flat!
                double baseFreq = u < 0.28
                    ? 365.0 + u * 55.0
                    : 380.0 - (u - 0.28) * 145.0;
                double wobble = Math.Sin(2.0 * Math.PI * 19.0 * t) * 12.0;
                phase += (2.0 * Math.PI * (baseFreq + wobble)) / sampleRate;

                // Buzzy kazoo membrane harmonics (sawtooth-ish nasal timbre)
                double buzz = Math.Sin(phase) * 0.55
                    + Math.Sin(phase * 2.0) * 0.40
                    + Math.Sin(phase * 3.0) * 0.34
                    + Math.Sin(phase * 4.0) * 0.22
                    + Math.Sin(phase * 5.0) * 0.14;
                double env = Math.Min(1.0, u * 16.0) * (1.0 - Math.Pow(u, 2.4));
                samples[i] = ClampSample(buzz * env * 0.26);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildSnowGlobeJingleWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 0.72;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            double[] chimeStarts = { 0.0, 0.11, 0.22, 0.34, 0.45 };
            double[] chimeFreqs = { 2637.0, 3136.0, 3520.0, 4186.0, 3136.0 };

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double sum = 0.0;
                for (int c = 0; c < chimeStarts.Length; c++)
                {
                    double dt = t - chimeStarts[c];
                    if (dt >= 0.0)
                    {
                        double env = Math.Exp(-dt * 9.5);
                        sum += (Math.Sin(2.0 * Math.PI * chimeFreqs[c] * dt) * 0.65
                              + Math.Sin(2.0 * Math.PI * (chimeFreqs[c] * 1.503) * dt) * 0.35) * env;
                    }
                }
                samples[i] = ClampSample(sum * 0.19);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildElectricShortCircuitWav()
        {
            const int sampleRate = 44100;
            const double durationSeconds = 1.25;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(19840);

            double[] zapTimes = { 0.04, 0.23, 0.41, 0.67, 0.88, 1.04 };
            double prev = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double white = rng.NextDouble() * 2.0 - 1.0;
                double hp = white - prev * 0.82;
                prev = white;

                // 60Hz electrical transformer hum + jagged high-voltage crackle bursts!
                double buzz = (Math.Sin(2.0 * Math.PI * 120.0 * t) * 0.35 + Math.Sin(2.0 * Math.PI * 360.0 * t) * 0.25)
                    * (0.4 + 0.6 * Math.Abs(Math.Sin(2.0 * Math.PI * 14.0 * t)));

                double zap = 0.0;
                for (int z = 0; z < zapTimes.Length; z++)
                {
                    double dt = t - zapTimes[z];
                    if (dt >= 0.0 && dt < 0.16)
                    {
                        double env = Math.Exp(-dt * 24.0);
                        double arc = hp * 0.85 + Math.Sin(2.0 * Math.PI * (1450.0 + dt * 2600.0) * dt) * 0.45;
                        zap += arc * env;
                    }
                }

                double fade = Math.Min(1.0, t * 25.0) * Math.Min(1.0, (durationSeconds - t) * 8.0);
                samples[i] = ClampSample((buzz * 0.28 + zap * 0.68) * fade * 0.50);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildTerminatorDrumBeatWav()
        {
            const int sampleRate = 44100;
            // Iconic 5-hit industrial metallic ostinato: DUN-DUN ... DUN ... DUN-DUN (4 full bars!)
            const double barLen = 1.68;
            const int bars = 4;
            const double durationSeconds = barLen * bars + 0.45;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(19841);

            // 5 iconic hit positions within each bar + accents (last 2 hits have heavy anvil clang!)
            double[] hitOffsets = { 0.00, 0.21, 0.56, 0.90, 1.11 };
            double[] hitAccent = { 1.00, 0.88, 0.96, 1.05, 1.15 };
            bool[] metallicAnvil = { false, false, true, true, true };

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double sum = 0.0;

                // Brooding low cinematic D-minor industrial synth drone underneath
                double droneEnv = Math.Min(1.0, t / 0.45) * Math.Min(1.0, (durationSeconds - t) / 0.65);
                double drone = (Math.Sin(2.0 * Math.PI * 36.71 * t) * 0.45
                              + Math.Sin(2.0 * Math.PI * 55.00 * t) * 0.25
                              + Math.Sin(2.0 * Math.PI * 73.42 * t) * 0.18) * droneEnv * 0.22;
                sum += drone;

                double noise = rng.NextDouble() * 2.0 - 1.0;

                for (int b = 0; b < bars; b++)
                {
                    double barStart = b * barLen;
                    for (int h = 0; h < hitOffsets.Length; h++)
                    {
                        double dt = t - (barStart + hitOffsets[h]);
                        if (dt < 0.0 || dt > 0.55)
                        {
                            continue;
                        }

                        // Deep booming industrial taiko / tom thud
                        double thudFreq = 98.0 * Math.Exp(-dt * 19.0) + 41.0;
                        double thud = Math.Sin(2.0 * Math.PI * thudFreq * dt) * Math.Exp(-dt * 9.5) * 0.72;
                        double punch = noise * Math.Exp(-dt * 65.0) * 0.35;

                        // Clanging steel anvil / pipe industrial overtones!
                        double clang = 0.0;
                        if (metallicAnvil[h])
                        {
                            double cEnv = Math.Exp(-dt * 8.2);
                            clang = (Math.Sin(2.0 * Math.PI * 412.0 * dt) * 0.36
                                   + Math.Sin(2.0 * Math.PI * 687.0 * dt) * 0.28
                                   + Math.Sin(2.0 * Math.PI * 1143.0 * dt) * 0.22
                                   + Math.Sin(2.0 * Math.PI * 1890.0 * dt) * 0.14) * cEnv * 0.48;
                        }

                        sum += (thud + punch + clang) * hitAccent[h] * 0.48;
                    }
                }

                samples[i] = ClampSample(sum);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildLaserClickWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.08;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(7741);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Crisp metallic laser-pen micro-switch click
                double click1 = Math.Exp(-t * 210.0) * (Math.Sin(2.0 * Math.PI * 3400.0 * t) * 0.55 + (rng.NextDouble() * 2.0 - 1.0) * 0.45);
                double dt2 = t - 0.018;
                double click2 = dt2 >= 0.0
                    ? Math.Exp(-dt2 * 180.0) * (Math.Sin(2.0 * Math.PI * 4600.0 * dt2) * 0.45 + (rng.NextDouble() * 2.0 - 1.0) * 0.25)
                    : 0.0;
                samples[i] = ClampSample((click1 + click2) * 0.52);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildLaserEyeFlashWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 1.15;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(9021);
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Dramatic blinding flash shimmer + descending sci-fi dazzle ring
                double freq = 1480.0 + 780.0 * Math.Exp(-t * 9.5) + Math.Sin(2.0 * Math.PI * 19.0 * t) * 42.0;
                phase += 2.0 * Math.PI * freq / sampleRate;

                double flashBurst = (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 22.0) * 0.38;
                double dazzleEnv = Math.Min(1.0, t / 0.012) * Math.Exp(-t * 2.75);
                double shimmer = (Math.Sin(phase) * 0.48
                                + Math.Sin(phase * 1.5) * 0.24
                                + Math.Sin(2.0 * Math.PI * 2650.0 * t) * 0.16 * Math.Exp(-t * 4.5)) * dazzleEnv;
                double lowPunch = Math.Sin(2.0 * Math.PI * (185.0 * Math.Exp(-t * 14.0) + 65.0) * t) * Math.Exp(-t * 11.0) * 0.42;

                samples[i] = ClampSample((flashBurst + shimmer + lowPunch) * 0.46);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildLighterFlickWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.62;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(5519);
            double lpNoise = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;
                lpNoise = lpNoise * 0.86 + raw * 0.14;

                double sum = 0.0;

                // Crisp flint-wheel metallic spark scrape at t = 0.00..0.09
                if (t < 0.09)
                {
                    double env = Math.Exp(-t * 34.0);
                    double wheelTeeth = 0.5 + 0.5 * Math.Sin(2.0 * Math.PI * 165.0 * t);
                    double scrape = (raw * 0.55 + Math.Sin(2.0 * Math.PI * 4900.0 * t) * 0.35) * wheelTeeth * env;
                    sum += scrape * 0.55;
                }

                // Warm butane flame "FWOOSH!" ignition starting at t = 0.08
                double dt = t - 0.08;
                if (dt >= 0.0)
                {
                    double whooshEnv = Math.Min(1.0, dt / 0.055) * Math.Exp(-dt * 4.8);
                    double flameBass = Math.Sin(2.0 * Math.PI * (110.0 - dt * 65.0) * dt) * Math.Exp(-dt * 12.0) * 0.45;
                    sum += (lpNoise * 1.65 * whooshEnv + flameBass) * 0.60;
                }

                samples[i] = ClampSample(sum);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildFireCrackleWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 1.85;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(3307);

            // Delicate, quiet dry paper / dry grass micro-crackles (no booming bonfire roar)
            double[] popTimes = new double[42];
            double[] popAmps = new double[42];
            double[] popFreqs = new double[42];
            for (int p = 0; p < popTimes.Length; p++)
            {
                popTimes[p] = 0.04 + rng.NextDouble() * (durationSeconds - 0.12);
                popAmps[p] = 0.25 + rng.NextDouble() * 0.75;
                popFreqs[p] = 3200.0 + rng.NextDouble() * 3400.0;
            }

            double prevRaw = 0.0;
            double midLp = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;

                // High-pass differentiated hiss gives authentic dry paper / grass fizz
                double highFizz = (raw - prevRaw) * 0.5;
                prevRaw = raw;
                midLp = midLp * 0.84 + highFizz * 0.16;

                double env = Math.Min(1.0, t / 0.14) * Math.Min(1.0, (durationSeconds - t) / 0.24);
                double whisperFlutter = 0.65 + 0.35 * Math.Sin(2.0 * Math.PI * 4.8 * t) * Math.Cos(2.0 * Math.PI * 9.3 * t);

                // Quiet papery sizzle bed
                double paperFizz = (highFizz * 0.45 + midLp * 0.95) * whisperFlutter * env * 0.11;

                // Tiny crisp dry-leaf / paper-fiber snaps & micro-crackles
                double crackles = 0.0;
                for (int p = 0; p < popTimes.Length; p++)
                {
                    double dt = t - popTimes[p];
                    if (dt >= 0.0 && dt < 0.011)
                    {
                        double snap = (highFizz * 0.70 + Math.Sin(2.0 * Math.PI * popFreqs[p] * dt) * 0.30) * Math.Exp(-dt * 440.0);
                        crackles += snap * popAmps[p] * 0.16;
                    }
                }

                samples[i] = ClampSample(paperFizz + crackles);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildInkDripSplotchWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.16;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(4421);
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Wet downward-then-upward liquid droplet plop + soft ink splash
                double freq = 260.0 + 460.0 * Math.Exp(-t * 42.0) + 180.0 * Math.Min(1.0, t / 0.06);
                phase += 2.0 * Math.PI * freq / sampleRate;
                double env = Math.Min(1.0, t / 0.008) * Math.Exp(-t * 24.0);
                double plop = Math.Sin(phase) * env * 0.50;
                double wet = (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 58.0) * 0.22;
                samples[i] = ClampSample(plop + wet);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildEraserScrubWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.36;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(6133);
            double bp = 0.0;
            double prev = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;
                double hp = raw - prev;
                prev = raw;
                bp = bp * 0.65 + hp * 0.35;

                // Two crisp back-and-forth rubber-on-paper scrub strokes
                double stroke = Math.Abs(Math.Sin(Math.PI * 2.0 * (t / durationSeconds)));
                double env = Math.Min(1.0, t / 0.02) * Math.Min(1.0, (durationSeconds - t) / 0.03);
                double rubberSqueak = Math.Sin(2.0 * Math.PI * (780.0 + stroke * 220.0) * t) * stroke * 0.08;
                samples[i] = ClampSample((bp * 0.42 * stroke + rubberSqueak) * env);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildSneakerStepWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.09;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(8291);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double thump = Math.Sin(2.0 * Math.PI * (145.0 * Math.Exp(-t * 28.0) + 55.0) * t) * Math.Exp(-t * 48.0) * 0.24;
                double rubber = (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 85.0) * 0.14;
                samples[i] = ClampSample(thump + rubber);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildVolumeChirpWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.14;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Classic Windows taskbar volume slider pop-ding
                double env = Math.Min(1.0, t / 0.006) * Math.Exp(-t * 26.0);
                double tone = (Math.Sin(2.0 * Math.PI * 880.0 * t) * 0.65
                             + Math.Sin(2.0 * Math.PI * 1318.5 * t) * 0.35) * env * 0.38;
                samples[i] = ClampSample(tone);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildPuzzleSlideWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.095;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(5101);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Soft tile glide + crisp wooden click-clack stop
                double slide = (rng.NextDouble() * 2.0 - 1.0) * Math.Min(1.0, t / 0.015) * Math.Exp(-t * 26.0) * 0.12;
                double dtClick = t - 0.048;
                double clack = dtClick >= 0.0
                    ? (Math.Sin(2.0 * Math.PI * 1240.0 * dtClick) * 0.48
                     + Math.Sin(2.0 * Math.PI * 620.0 * dtClick) * 0.34
                     + (rng.NextDouble() * 2.0 - 1.0) * 0.25) * Math.Exp(-dtClick * 145.0) * 0.42
                    : 0.0;
                samples[i] = ClampSample(slide + clack);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildJigsawSnapWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.11;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(9473);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Min(1.0, t / 0.004) * Math.Exp(-t * 62.0);
                double snap = (Math.Sin(2.0 * Math.PI * (680.0 + 480.0 * Math.Exp(-t * 60.0)) * t) * 0.55
                             + (rng.NextDouble() * 2.0 - 1.0) * 0.40) * env * 0.42;
                samples[i] = ClampSample(snap);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildFlySwatSmackWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.19;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(7319);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double noise = rng.NextDouble() * 2.0 - 1.0;
                // Crisp rolled-paper/flyswatter SLAP against glass + tiny wet squish
                double slap = noise * Math.Exp(-t * 48.0) * 0.58;
                double thwack = Math.Sin(2.0 * Math.PI * (220.0 * Math.Exp(-t * 22.0) + 62.0) * t) * Math.Exp(-t * 32.0) * 0.52;
                double dtSquish = t - 0.025;
                double squish = dtSquish >= 0.0
                    ? Math.Sin(2.0 * Math.PI * (520.0 - dtSquish * 2400.0) * dtSquish) * Math.Exp(-dtSquish * 42.0) * 0.22
                    : 0.0;
                samples[i] = ClampSample(slap + thwack + squish);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildDotMatrixPrintWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.52;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(1994);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double sum = 0.0;

                // Classic 1994 9-pin dot-matrix head buzz (BZZZT!) during t = 0.00..0.34
                if (t < 0.34)
                {
                    double burstEnv = Math.Min(1.0, t / 0.012) * Math.Min(1.0, (0.34 - t) / 0.02);
                    // Rapid 9-pin solenoid impact buzz (~140 Hz carrier + high metallic harmonics)
                    double pinCycle = Math.Sin(2.0 * Math.PI * 148.0 * t);
                    double buzz = (Math.Sign(pinCycle) * 0.25
                                 + Math.Sin(2.0 * Math.PI * 980.0 * t) * 0.32
                                 + Math.Sin(2.0 * Math.PI * 1960.0 * t) * 0.24
                                 + (rng.NextDouble() * 2.0 - 1.0) * 0.20) * burstEnv * 0.26;
                    sum += buzz;
                }

                // Mechanical tractor-feed stepper advance (CHKK!) at t = 0.36..0.48
                double dtFeed = t - 0.36;
                if (dtFeed >= 0.0 && dtFeed < 0.12)
                {
                    double stepEnv = Math.Exp(-dtFeed * 34.0);
                    double ratchet = Math.Sin(2.0 * Math.PI * 340.0 * dtFeed) * (0.5 + 0.5 * Math.Sin(2.0 * Math.PI * 75.0 * dtFeed));
                    sum += (ratchet * 0.32 + (rng.NextDouble() * 2.0 - 1.0) * 0.16) * stepEnv * 0.35;
                }

                samples[i] = ClampSample(sum);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildRimshotBaDumTssWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 1.05;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(4044);
            double prevNoise = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;
                double hpNoise = (raw - prevNoise) * 0.5;
                prevNoise = raw;

                double sum = 0.0;

                // "BA!" — crisp snare hit at t = 0.00
                if (t < 0.18)
                {
                    double snare = (Math.Sin(2.0 * Math.PI * 210.0 * t) * 0.45 + raw * 0.55) * Math.Exp(-t * 32.0);
                    sum += snare * 0.46;
                }

                // "DUM!" — lower tom hit at t = 0.18
                double dt2 = t - 0.18;
                if (dt2 >= 0.0 && dt2 < 0.26)
                {
                    double tomFreq = 165.0 * Math.Exp(-dt2 * 14.0) + 92.0;
                    double tom = Math.Sin(2.0 * Math.PI * tomFreq * dt2) * Math.Exp(-dt2 * 15.0);
                    sum += tom * 0.54;
                }

                // "TSSSS!" — bright splashy hi-hat/crash cymbal shimmer at t = 0.38
                double dt3 = t - 0.38;
                if (dt3 >= 0.0)
                {
                    double cymEnv = Math.Min(1.0, dt3 / 0.008) * Math.Exp(-dt3 * 4.4);
                    double metallic = (hpNoise * 0.72
                                     + Math.Sin(2.0 * Math.PI * 3840.0 * dt3) * 0.12
                                     + Math.Sin(2.0 * Math.PI * 5210.0 * dt3) * 0.10
                                     + Math.Sin(2.0 * Math.PI * 6920.0 * dt3) * 0.08) * cymEnv;
                    sum += metallic * 0.38;
                }

                samples[i] = ClampSample(sum);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildDiscoPartyLoopWav()
        {
            const int sampleRate = 22050;
            const double bpm = 124.0;
            const double beatLen = 60.0 / bpm;
            const double durationSeconds = beatLen * 5.5; // ~2.66s seamless disco bar groove!
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(1979);

            // Funky 70s/90s octave disco bassline (A2 -> A3 -> C3 -> D3 -> E3 -> G3)
            double[] bassFreqs = { 110.0, 220.0, 110.0, 220.0, 130.81, 261.63, 146.83, 293.66, 164.81, 329.63, 196.0 };
            double halfBeat = beatLen * 0.5;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;

                // Four-on-the-floor punchy disco kick on every beat
                double beatFrac = (t % beatLen);
                double kickFreq = 135.0 * Math.Exp(-beatFrac * 26.0) + 46.0;
                double kick = Math.Sin(2.0 * Math.PI * kickFreq * beatFrac) * Math.Exp(-beatFrac * 14.0) * 0.36;

                // Offbeat crisp open hi-hat ("ts-ts-ts")
                double hatT = ((t + halfBeat) % beatLen);
                double hihat = raw * Math.Exp(-hatT * 42.0) * 0.14;

                // Funky octave synth-disco bass + bright Rhodes chord stab on beats 2 & 4
                int step = (int)(t / halfBeat) % bassFreqs.Length;
                double stepT = t % halfBeat;
                double bf = bassFreqs[step];
                double bassEnv = Math.Min(1.0, stepT / 0.008) * Math.Exp(-stepT * 5.5);
                double bass = (Math.Sin(2.0 * Math.PI * bf * t) * 0.65 + Math.Sin(2.0 * Math.PI * bf * 2.0 * t) * 0.25) * bassEnv * 0.24;

                int beatIdx = (int)(t / beatLen);
                double stab = 0.0;
                if (beatIdx % 2 == 1 && beatFrac < 0.22)
                {
                    double sEnv = Math.Exp(-beatFrac * 16.0);
                    stab = (Math.Sin(2.0 * Math.PI * 440.0 * t) + Math.Sin(2.0 * Math.PI * 523.25 * t) + Math.Sin(2.0 * Math.PI * 659.25 * t)) * sEnv * 0.09;
                }

                double env = Math.Min(1.0, t / 0.04) * Math.Min(1.0, (durationSeconds - t) / 0.12);
                samples[i] = ClampSample((kick + hihat + bass + stab) * env);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildWizardWandCastWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.85;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];

            // Sparkling ascending magic harp/glockenspiel glissando!
            double[] notes = { 587.33, 659.25, 783.99, 987.77, 1174.66, 1567.98, 1975.53, 2349.32 };
            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double sum = 0.0;
                for (int n = 0; n < notes.Length; n++)
                {
                    double dt = t - n * 0.068;
                    if (dt < 0.0) continue;
                    double env = Math.Min(1.0, dt / 0.006) * Math.Exp(-dt * 7.2);
                    double shimmer = 1.0 + 0.12 * Math.Sin(2.0 * Math.PI * 22.0 * dt);
                    sum += (Math.Sin(2.0 * Math.PI * notes[n] * dt) * 0.65 + Math.Sin(2.0 * Math.PI * notes[n] * 2.0 * dt) * 0.25) * env * shimmer * 0.16;
                }
                samples[i] = ClampSample(sum);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildIceFreezeCrackleWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.95;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(2731);
            double prev = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;
                double hp = (raw - prev) * 0.5;
                prev = raw;

                double env = Math.Min(1.0, t / 0.05) * Math.Exp(-t * 2.6);
                double wind = hp * env * 0.20;
                // High crystalline ice-chime crackles
                double chime = (Math.Sin(2.0 * Math.PI * 2680.0 * t) * Math.Exp(-((t % 0.14) * 35.0))
                              + Math.Sin(2.0 * Math.PI * 3920.0 * t) * Math.Exp(-(((t + 0.06) % 0.17) * 42.0))) * env * 0.24;
                samples[i] = ClampSample(wind + chime);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildBubblePopMagicWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.14;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                // Quick upward pitch-bloop pop!
                double freq = 380.0 + 1150.0 * Math.Min(1.0, t / 0.075);
                phase += 2.0 * Math.PI * freq / sampleRate;
                double env = Math.Min(1.0, t / 0.005) * Math.Exp(-t * 28.0);
                samples[i] = ClampSample(Math.Sin(phase) * env * 0.45);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildFrogRibbitWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.34;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double sum = 0.0;
                // Two-syllable croaky cartoon "RIB-BIT!"
                if (t < 0.13 || (t > 0.17 && t < 0.31))
                {
                    double local = t < 0.13 ? t / 0.13 : (t - 0.17) / 0.14;
                    double freq = (t < 0.13 ? 165.0 : 210.0) + local * 185.0;
                    phase += 2.0 * Math.PI * freq / sampleRate;
                    double croakMod = 0.55 + 0.45 * Math.Sin(2.0 * Math.PI * 44.0 * t);
                    double env = Math.Sin(local * Math.PI);
                    sum = (Math.Sin(phase) * 0.65 + Math.Sin(phase * 2.0) * 0.25) * croakMod * env * 0.36;
                }
                samples[i] = ClampSample(sum);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildThunderBoomWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 1.45;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(9917);
            double lp = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;
                lp = lp * 0.96 + raw * 0.04;

                // Sharp initial lightning crack + deep rolling thunder rumble!
                double crack = raw * Math.Exp(-t * 36.0) * 0.48;
                double rollMod = 0.65 + 0.35 * Math.Sin(2.0 * Math.PI * 5.2 * t) * Math.Cos(2.0 * Math.PI * 3.1 * t);
                double rumble = lp * 4.2 * Math.Min(1.0, t / 0.04) * Math.Exp(-t * 1.95) * rollMod * 0.55;
                samples[i] = ClampSample(crack + rumble);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildDartThrowWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.14;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(4411);
            double bp = 0.0;
            double lp = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;
                lp = lp * 0.72 + raw * 0.28;
                bp = bp * 0.84 + (raw - lp) * 0.35;
                double env = Math.Sin(Math.PI * (t / durationSeconds)) * Math.Exp(-t * 10.0);
                double whistle = Math.Sin(2.0 * Math.PI * (1450.0 - 780.0 * (t / durationSeconds)) * t) * 0.12;
                samples[i] = ClampSample((bp * 1.45 + whistle) * env * 0.42);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildDartThunkWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.16;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(4423);
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double freq = 185.0 * Math.Exp(-t * 28.0) + 68.0;
                phase += 2.0 * Math.PI * freq / sampleRate;
                double thud = Math.Sin(phase) * Math.Exp(-t * 32.0) * 0.62;
                double corkClick = (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 120.0) * 0.32;
                double twang = Math.Sin(2.0 * Math.PI * 520.0 * t) * Math.Exp(-t * 42.0) * 0.14;
                samples[i] = ClampSample(thud + corkClick + twang);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildPeashooterPuffWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.11;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(5519);
            double lp = 0.0;
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;
                double raw = rng.NextDouble() * 2.0 - 1.0;
                lp = lp * 0.65 + raw * 0.35;
                double freq = 420.0 + 680.0 * p;
                phase += 2.0 * Math.PI * freq / sampleRate;
                double env = Math.Sin(Math.PI * p) * Math.Exp(-t * 12.0);
                double pop = Math.Sin(phase) * 0.34 + (raw - lp) * 0.55;
                samples[i] = ClampSample(pop * env * 0.55);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildBalloonPopWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 0.17;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(5527);
            double lp = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;
                lp = lp * 0.85 + raw * 0.15;
                // Sharp rubber snap burst + crisp low-mid air pop + brief airy tail
                double snap = raw * Math.Exp(-t * 95.0) * 0.82;
                double airThump = Math.Sin(2.0 * Math.PI * (240.0 - 140.0 * Math.Min(1.0, t / 0.04)) * t) * Math.Exp(-t * 48.0) * 0.45;
                double tail = lp * Math.Exp(-t * 24.0) * 0.25;
                samples[i] = ClampSample((snap + airThump + tail) * 0.72);
            }

            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildFlamethrowerRoarWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 2.6;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(6101);
            double lp1 = 0.0, lp2 = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double raw = rng.NextDouble() * 2.0 - 1.0;
                lp1 = lp1 * 0.90 + raw * 0.10;
                lp2 = lp2 * 0.97 + raw * 0.03;
                double env = Math.Min(1.0, t / 0.18) * (t > durationSeconds - 0.45 ? Math.Max(0.0, (durationSeconds - t) / 0.45) : 1.0);
                double whoosh = 0.72 + 0.28 * Math.Sin(2.0 * Math.PI * 3.8 * t);
                double crackle = (rng.NextDouble() < 0.004) ? (rng.NextDouble() * 2.0 - 1.0) * 0.35 : 0.0;
                samples[i] = ClampSample(((lp1 * 1.35 + lp2 * 2.2) * whoosh + crackle) * env * 0.38);
            }
            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildUfoThereminWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 2.4;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            double phase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double p = t / durationSeconds;
                double baseFreq = 540.0 + 280.0 * Math.Sin(Math.PI * p) + 85.0 * Math.Sin(2.0 * Math.PI * 5.8 * t);
                phase += 2.0 * Math.PI * baseFreq / sampleRate;
                double env = Math.Min(1.0, t / 0.22) * (t > durationSeconds - 0.35 ? Math.Max(0.0, (durationSeconds - t) / 0.35) : 1.0);
                double tone = Math.Sin(phase) * 0.72 + Math.Sin(phase * 2.0) * 0.14;
                samples[i] = ClampSample(tone * env * 0.34);
            }
            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildUnderwaterBubblesWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 1.65;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(6209);

            // Generate 14 cheerful rising pitch-chirp bloop bubbles!
            double[] starts = new double[14];
            double[] baseF = new double[14];
            for (int b = 0; b < 14; b++)
            {
                starts[b] = b * 0.105 + rng.NextDouble() * 0.05;
                baseF[b] = 280.0 + rng.NextDouble() * 340.0;
            }

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double sum = 0.0;
                for (int b = 0; b < 14; b++)
                {
                    double dt = t - starts[b];
                    if (dt < 0.0 || dt > 0.095) continue;
                    double bp = dt / 0.095;
                    double freq = baseF[b] * (1.0 + bp * 1.35);
                    double env = Math.Sin(Math.PI * bp);
                    sum += Math.Sin(2.0 * Math.PI * freq * dt) * env * 0.24;
                }
                samples[i] = ClampSample(sum);
            }
            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildArcadeClawJingleWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 1.80;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            double[] notes = { 523.25, 659.25, 783.99, 659.25, 880.0, 783.99, 659.25, 587.33, 523.25, 659.25, 783.99, 1046.5 };
            double noteDur = durationSeconds / notes.Length;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                int idx = Math.Min(notes.Length - 1, (int)(t / noteDur));
                double nt = (t - idx * noteDur) / noteDur;
                double env = Math.Min(1.0, nt / 0.08) * Math.Exp(-nt * 2.4);
                double sq = Math.Sign(Math.Sin(2.0 * Math.PI * notes[idx] * t)) * 0.16 + Math.Sin(2.0 * Math.PI * notes[idx] * t) * 0.18;
                samples[i] = ClampSample(sq * env);
            }
            return EncodePcm16MonoWav(samples, sampleRate);
        }

        private static byte[] BuildLeafBlowerRoarWav()
        {
            const int sampleRate = 22050;
            const double durationSeconds = 2.4;
            int sampleCount = (int)(sampleRate * durationSeconds);
            short[] samples = new short[sampleCount];
            Random rng = new Random(6317);
            double lp = 0.0;
            double motorPhase = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / sampleRate;
                double rpm = 62.0 + 48.0 * Math.Min(1.0, t / 0.45) + 8.0 * Math.Sin(2.0 * Math.PI * 2.5 * t);
                motorPhase += 2.0 * Math.PI * rpm / sampleRate;
                double buzz = (Math.Sin(motorPhase) * 0.35 + Math.Sin(motorPhase * 2.0) * 0.22 + Math.Sin(motorPhase * 3.0) * 0.12);
                double raw = rng.NextDouble() * 2.0 - 1.0;
                lp = lp * 0.86 + raw * 0.14;
                double env = Math.Min(1.0, t / 0.20) * (t > durationSeconds - 0.40 ? Math.Max(0.0, (durationSeconds - t) / 0.40) : 1.0);
                samples[i] = ClampSample((buzz * 0.34 + lp * 1.45) * env * 0.36);
            }
            return EncodePcm16MonoWav(samples, sampleRate);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopAll();
        }
    }
}
