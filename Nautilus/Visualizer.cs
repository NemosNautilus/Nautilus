using LibForge.Midi;
using LibOrbisPkg.PFS;
using LibOrbisPkg.PKG;
using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;
using MidiCS;
using Nautilus.LibForge.SongData;
using Nautilus.Properties;
using Nautilus.Texture;
using Nautilus.x360;
using NautilusFREE;
using Newtonsoft.Json.Linq;
using SCEllSharp.NPDRM;
using SCEllSharp.PKG;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using Un4seen.Bass;
using Un4seen.Bass.AddOn.Enc;
using Un4seen.Bass.AddOn.EncFlac;
using Un4seen.Bass.AddOn.EncMp3;
using Un4seen.Bass.AddOn.EncOgg;
using Un4seen.Bass.AddOn.EncOpus;
using Un4seen.Bass.AddOn.Mix;
using Un4seen.Bass.AddOn.Opus;
using Un4seen.Bass.Misc;
using Encoder = System.Drawing.Imaging.Encoder;

namespace Nautilus
{
    public partial class Visualizer : Form
    {
        private static int intVocals;
        private string imgLink;
        public string sCON;
        private bool reset;
        private PictureBox pictureFrom;
        private int clicks;
        private readonly Color DefaultColorDark = Color.FromArgb(54, 54, 54);
        private readonly Color DefaultColorLight = Color.FromArgb(208, 208, 208);
        private readonly Color ChartRed = Color.FromArgb(255, 0, 0);
        private readonly Color ChartGreen = Color.FromArgb(0, 255, 0);
        private Color songColor;
        private Color artistColor;
        private Color timeColor;
        private Color albumColor;
        private Color yearColor;
        private Color genreColor;
        private bool bRhythm;
        private int mouseX;
        private int mouseY;
        private string author;
        public string origAuthor;
        private Bitmap bitmap;
        private readonly string inputFile = "";
        private Point logoLocation;
        private readonly NemoTools Tools;
        public DTAParser Parser;
        private string Rating;
        private Color RatingColor;
        private bool loading;
        private decimal song1;
        private decimal song2;
        private decimal artist1;
        private decimal artist2;
        public bool UseOverlay;
        private bool isXOnly;
        public string ThemeName;
        private string ActiveFont;
        private string CustomFontName;
        private bool ProKeysEnabled = true;
        private readonly string config;
        private bool PlayDrums;
        private bool PlayBass;
        private bool PlayGuitar;
        private bool PlayKeys;
        private bool PlayVocals;
        private bool PlayCrowd;
        private bool PlayBacking;
        private double PlaybackSeconds;
        private string ImageOut;
        public bool isRunningShortcut;
        private int BassMixer;
        private int BassStream;
        private const int BassBuffer = 1000;
        private const double FadeTime = 3.0;
        public double VolumeLevel = 12.5;
        private string UserProfile = "";
        private float songX = 272f;
        private float songY = 33f;
        private float artistX = 272f;
        private float artistY = 75f;
        private float yearY = 112f;
        private float yearX = 518f;
        private const float albumX = 277f;
        private const float albumY = 112f;
        private const float genreX = 278f;
        private float genreY = 130f;
        private const float TimeLeft = 538f;
        private const float TimeTop = 32f;
        private const float ratingX = 518f;
        private const float ratingY = 130f;
        private Image RESOURCE_PRO_BASS;
        private Image RESOURCE_PRO_GUITAR;
        private Image RESOURCE_PRO_KEYS;
        private Image RESOURCE_DIFF_NOPART;
        private Image RESOURCE_DIFF_0;
        private Image RESOURCE_DIFF_1;
        private Image RESOURCE_DIFF_2;
        private Image RESOURCE_DIFF_3;
        private Image RESOURCE_DIFF_4;
        private Image RESOURCE_DIFF_5;
        private Image RESOURCE_DIFF_6;
        private Image RESOURCE_HARM2;
        private Image RESOURCE_HARM3;
        private Image RESOURCE_2X;
        private Image RESOURCE_ALBUM_ART;
        private Image RESOURCE_THEME;
        private Image RESOURCE_AUTHOR_LOGO;
        private Image RESOURCE_ICON1;
        private Image RESOURCE_ICON2;
        private readonly nTools nautilus3;
        private bool isTBRBDLC;
        private bool isGDRBDLC;
        private int maxHeight = 778;
        private int minHeight = 682;
        private readonly List<int> BassStreams;
        private string[] opusFiles;
        private string[] oggFiles;
        private string[] mp3Files;
        private string[] wavFiles;
        private string[] cltFiles;
        private bool isFortniteMultichannel;
        private bool isOpus;
        private bool isOgg;
        private bool isMP3;
        private bool isWAV;
        private bool isFNF;
        private bool isWEM;
        private bool BASS_INIT;
        private string powerGigAudioPath;
        private string djHeroAudioPath;
        private bool isBandFuse;
        private bool isYARG;
        private bool isGHWTDE;
       
        private readonly MIDIStuff MIDITools;
        private string fortniteAudioPath;
        private bool volSlide;
        private string songArtist;
        private string songAlbum;
        private Image rb3Version;
        private Image expertOnly;
        private Image catEMH;
        private LibVLC _libVLC;
        private MediaPlayer _mediaPlayer;
        private VideoView videoView;
        private bool videoIsFullScreen = false;
        private Media _currentVlcMedia;
        private string _songVideoPath;

        private readonly object _vlcQueueLock = new object();
        private Task _vlcQueue = Task.CompletedTask;

        private readonly Stopwatch _videoSyncClock =
            Stopwatch.StartNew();

        private const int VideoSyncInterval = 500;
        private const int VideoSyncTolerance = 1000;
        private int _videoRequestVersion;

        private bool _videoClosing;
        private bool _videoCloseReady;
        private Dictionary<string, Func<int>> bandFuseFactories =
    new Dictionary<string, Func<int>>(
        StringComparer.OrdinalIgnoreCase);

        [DllImport(@"bin\bass_vgmstream.dll", CallingConvention = CallingConvention.Cdecl, ExactSpelling = true)]
        private static extern int BASS_VGMSTREAM_StreamCreate([MarshalAs(UnmanagedType.LPUTF8Str)] string file, BASSFlag flags);

        public Visualizer(Color ButtonBackColor, Color ButtonTextColor, string inFile)
        {
            InitializeComponent();
            Core.Initialize();
            this.SetStyle(ControlStyles.UserMouse, true);

            Core.Initialize();

            var options = new[]
            {
            "--vout=d3d11", // Ensure Direct3D 11 is used if available
            "--no-audio", // Disable audio processing
            "--no-sub-autodetect-file", // Skip subtitle loading
            "--no-video-title-show" // Hide overlay text on videos
        };

            _libVLC = new LibVLC(options);
            _mediaPlayer = new MediaPlayer(_libVLC);
            _mediaPlayer.Volume = 0; //always muted                     

            videoView = new VideoView
            {
                Width = 256,
                Height = 256,
                MediaPlayer = _mediaPlayer,
                Dock = DockStyle.Fill
            };

            this.Controls.Add(videoView);

            intVocals = 1;
            inputFile = inFile;
            config = Application.StartupPath + "\\bin\\config\\visualizer.config";
            Tools = new NemoTools();
            nautilus3 = new nTools();
            Parser = new DTAParser();
            MIDITools = new MIDIStuff();
            picLogo.AllowDrop = true;
            BassStreams = new List<int>();
            opusFiles = new string[20];
            oggFiles = new string[20];
            mp3Files = new string[20];
            wavFiles = new string[20];
            cltFiles = new string[20];
            var author_logo = Application.StartupPath + "\\author.png";
            if (File.Exists(author_logo))
            {
                GetLogo(author_logo);
            }            
            var formButtons = new List<Button>{btnLoad,btnClear,btnSave};
            foreach (var button in formButtons)
            {
                button.BackColor = ButtonBackColor;
                button.ForeColor = ButtonTextColor;
                button.FlatAppearance.MouseOverBackColor = button.BackColor == Color.Transparent ? Color.FromArgb(127, Color.AliceBlue.R, Color.AliceBlue.G, Color.AliceBlue.B) : Tools.LightenColor(button.BackColor);
            } 
            loadImages();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x210 && m.WParam.ToInt32() == 513)
            {
                var cursorPosition = videoView.PointToClient(Cursor.Position);

                if (cursorPosition.X >= 0 && cursorPosition.X < videoView.Width &&
                    cursorPosition.Y >= 0 && cursorPosition.Y < videoView.Height)
                {
                    videoIsFullScreen = !videoIsFullScreen;
                    if (videoIsFullScreen)
                    {
                        videoView.Parent = picVisualizer;
                        videoView.Width = picVisualizer.Width;
                        videoView.Height = picVisualizer.Height;
                    }
                    else
                    {
                        videoView.Parent = picAlbumArt;
                        videoView.Width = picAlbumArt.Width;
                        videoView.Height = picAlbumArt.Height;
                    }
                    videoView.BringToFront();
                }
            }

            base.WndProc(ref m);
        }

        private void loadImages()
        {
            try
            {
                picVisualizer.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\background.png");
                RESOURCE_PRO_BASS = Tools.NemoLoadImage(Application.StartupPath + "\\res\\pBass.png");
                RESOURCE_PRO_GUITAR = Tools.NemoLoadImage(Application.StartupPath + "\\res\\pGuitar.png");
                RESOURCE_PRO_KEYS = Tools.NemoLoadImage(Application.StartupPath + "\\res\\pKeys.png");
                RESOURCE_DIFF_0 = Tools.NemoLoadImage(Application.StartupPath + "\\res\\diff0.png");
                RESOURCE_DIFF_1 = Tools.NemoLoadImage(Application.StartupPath + "\\res\\diff1.png");
                RESOURCE_DIFF_2 = Tools.NemoLoadImage(Application.StartupPath + "\\res\\diff2.png");
                RESOURCE_DIFF_3 = Tools.NemoLoadImage(Application.StartupPath + "\\res\\diff3.png");
                RESOURCE_DIFF_4 = Tools.NemoLoadImage(Application.StartupPath + "\\res\\diff4.png");
                RESOURCE_DIFF_5 = Tools.NemoLoadImage(Application.StartupPath + "\\res\\diff5.png");
                RESOURCE_DIFF_6 = Tools.NemoLoadImage(Application.StartupPath + "\\res\\diff6.png");
                RESOURCE_DIFF_NOPART = Tools.NemoLoadImage(Application.StartupPath + "\\res\\nopart.png");
                RESOURCE_HARM2 = Tools.NemoLoadImage(Application.StartupPath + "\\res\\harm2.png");
                RESOURCE_HARM3 = Tools.NemoLoadImage(Application.StartupPath + "\\res\\harm3.png");
                RESOURCE_2X = Tools.NemoLoadImage(Application.StartupPath + "\\res\\2x.png");
                picMulti.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\multi.png");
                picKaraoke.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\karaoke.png");
                picConvert1.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\convert.png");
                catEMH = Tools.NemoLoadImage(Application.StartupPath + "\\res\\cat.png");
                expertOnly = Tools.NemoLoadImage(Application.StartupPath + "\\res\\xonly.png");
                rb3Version = Tools.NemoLoadImage(Application.StartupPath + "\\res\\rb3.png");
                picRBass.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\rbass.png");
                picRKeys.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\rkeys.png");
                picDIYStems.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\diy_multitrack.png");
                picPartial.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\partial_multitrack.png");
                picUnpitched.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\unpitched_vocals.png");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading one or more of the resource images:\n" + ex.Message, "Visualizer", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }

        private bool isFontAvailable(string[] FontNames, bool isMyriad = false)
        {
            try
            {
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                {
                    foreach (var fontName in FontNames)
                    {
                        if (fonts.Families.Any(f => f.Name.Equals(fontName, StringComparison.OrdinalIgnoreCase)))
                        {
                            if (isMyriad) ActiveFont = fontName;
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        public void ReadMidi(string midiFile)
        {
            MIDITools.Initialize(true);
            MIDITools.ReadMIDIFile(midiFile, 0, true);
            try
            {
                if (MIDITools.LyricsVocals.Lyrics.Any() || MIDITools.PhrasesVocals.Phrases.Any())
                {
                    lblLyrics.Visible = true;
                }
                else
                {
                    lblLyrics.Visible = false;
                }
            }
            catch
            {
                lblLyrics.Visible = false;
            }
            if (isXOnly) return;
            if (Tools.DoesMidiHaveEMH(midiFile, ProKeysEnabled)) return;
            if ((picIcon1.Image != null && picIcon2.Image != null) || isXOnly || Tools.MIDI_ERROR_MESSAGE.ToLowerInvariant().Contains("could not load midi file")) return;
            sendIcon(expertOnly);
            if (MessageBox.Show("Marked as expert only based on MIDI file\n\nClick OK to see more details, click Cancel to go back",
                    Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Information) == DialogResult.OK)
            {
                MessageBox.Show(Tools.MIDI_ERROR_MESSAGE, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            isXOnly = true;
        }

        private void AdjustImageParent(Control image, Control parent)
        {
            var pos = PointToScreen(image.Location);
            pos = parent.PointToClient(pos);
            image.Parent = parent;
            image.Location = pos;
            image.BackColor = Color.Transparent;
        }

        private async Task doImages()
        {
            //the following mess of code is necessary to get the transparency to show the image and not the form
            //separated here so I can just hide this whole bunch of crap

            AdjustImageParent(proGuitar, picVisualizer);
            AdjustImageParent(proBass, picVisualizer);
            AdjustImageParent(pic2x, picVisualizer);
            AdjustImageParent(proKeys, picVisualizer);
            AdjustImageParent(picHarm, picVisualizer);
            AdjustImageParent(diffGuitar, picVisualizer);
            AdjustImageParent(diffBass, picVisualizer);
            AdjustImageParent(diffDrums, picVisualizer);
            AdjustImageParent(diffVocals, picVisualizer);
            AdjustImageParent(diffKeys, picVisualizer);
            AdjustImageParent(picIcon1, picVisualizer);
            AdjustImageParent(picIcon2, picVisualizer);
            AdjustImageParent(picAlbumArt, picVisualizer);           
            AdjustImageParent(picWorking, picAlbumArt);
            AdjustImageParent(picLogo, picAlbumArt);

            picSlider.Parent = picLine;
            picSlider.Location = new Point(0,0);

            picWorking.BringToFront();
            picLogo.BringToFront();            
            logoLocation = picLogo.Location;
                        
            videoView.Parent = picAlbumArt;
            videoView.Left = 0;
            videoView.Top = 0;
            videoView.BringToFront();

            await loadDefaults().ConfigureAwait(true);
        }

        private int CreateBandFuseStream(string audio)
        {
            if (bandFuseFactories.TryGetValue(audio, out var factory))
            {
                return factory();
            }

            return BandFuseAudio.CreateStream(audio);
        }

        private async Task loadDefaults()
        {
            reset = true;
            StopPlayback();
            bandFuseFactories.Clear();
            await ClearSongVideoAsync().ConfigureAwait(true);
            ClearAlbumArtwork();
            ClearSongWorkFolder();
            nautilus3.PlayingSongOggData = null;

            sCON = "";
            volSlide = false;
            djHeroAudioPath = null;
            isTBRBDLC = false;
            isGDRBDLC = false;
            isBandFuse = false;
            isGHWTDE = false;
            MIDITools.Initialize(true);
            lblLyrics.Invalidate();
            lblLyrics.Visible = false;                        
            picPlayPause.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\play.png");
            picPlayPause.Tag = "play";
            Height = minHeight;
            picPlayPause.Cursor = Cursors.WaitCursor;
            picStop.Cursor = Cursors.WaitCursor;
            UpdateTime();
            isXOnly = false;
            loading = false;
            txtSong.Visible = true;
            txtSong1.Visible = false;
            txtSong2.Visible = false;
            txtArtist.Visible = true;
            txtArtist1.Visible = false;
            txtArtist2.Visible = false;
            picIcon1.Image = null;
            picIcon2.Image = null;
            txtSong.Text = null;
            txtSong1.Text = null;
            txtSong2.Text = null;
            txtArtist.Text = null;
            txtArtist1.Text = null;
            txtArtist2.Text = null;
            txtTime.Text = null;
            txtAlbum.Text = null;
            txtTrack.Text = null;
            txtYear.Text = null;
            txtYear2.Text = null;
            txtGenre.Text = null;
            txtSubGenre.Text = null;
            chkGenre.Checked = true;
            chkSubGenre.Checked = false;
            SplitJoinArtist.Text = "SPLIT";
            SplitJoinSong.Text = "SPLIT";
            UseOverlay = false;
            diffGuitar.Tag = -1;
            diffBass.Tag = -1;
            diffDrums.Tag = -1;
            diffKeys.Tag = -1;
            diffVocals.Tag = -1;
            proKeys.Tag = 0;
            proGuitar.Tag = 0;
            proBass.Tag = 0;
            pic2x.Tag = 0;
            intVocals = 1;
            toolTip1.SetToolTip(diffGuitar, "No Part");
            toolTip1.SetToolTip(diffBass, "No Part");
            toolTip1.SetToolTip(diffDrums, "No Part");
            toolTip1.SetToolTip(diffVocals, "No Part");
            toolTip1.SetToolTip(diffKeys, "No Part");
            opusFiles = Array.Empty<string>();
            oggFiles = Array.Empty<string>();
            wavFiles = Array.Empty<string>();
            mp3Files = Array.Empty<string>();
            cltFiles = Array.Empty<string>();

            PlaybackSeconds = 0.0;

            isOpus = false;
            isOgg = false;
            isWAV = false;
            isMP3 = false;
            isFortniteMultichannel = false;
            isWEM = false;
            isFNF = false;
            isYARG = false;

            powerGigAudioPath = null;
            rsAudioFile = null;
            fortniteAudioPath = null;
            if (string.IsNullOrWhiteSpace(UserProfile))
            {
                numFontName.Value = 20;
                numFontArtist.Value = 20;
                numFontTime.Value = 18;
                songColor = DefaultColorDark;
                barSong.BackColor = songColor;
                artistColor = DefaultColorLight;
                barArtist.BackColor = artistColor;
                timeColor = DefaultColorDark;
                barTime.BackColor = timeColor;
                albumColor = DefaultColorLight;
                barAlbum.BackColor = albumColor;
                yearColor = DefaultColorLight;
                barYear.BackColor = yearColor;
                genreColor = DefaultColorLight;
                barGenre.BackColor = genreColor;
            }
            else
            {
                loadProfile();
            }
            picVisualizer.Cursor = Cursors.Default;
            Cursor = Cursors.Default;
            songX = 272f;
            songY = 33f;
            yearY = 112f;
            artistX = 272f;
            artistY = 75f;
            genreY = 130f;
            lblTop.Text = "";
            lblBottom.Text = "";
            lblBottom.Cursor = Cursors.Default;
            lblBottom.ForeColor = Color.Black;
            origAuthor = "";
            picWorking.Visible = false;
            songArtist = "";
            songAlbum = "";
            song1 = 0;
            song2 = 0;
            artist1 = 0;
            artist2 = 0;
            cboRating.SelectedIndex = 3;
            bRhythm = false;
            try
            {
                picPlayPause.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\play.png");
                picStop.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\stop.png");
                picLine.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\line.png");
                picSlider.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\slider.png");
                picVolume.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\speaker.png");
            }
            catch (Exception)
            {
                MessageBox.Show("There was an error loading the playback images, make sure you haven't deleted any files", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }            
            RESOURCE_ICON1 = null;
            RESOURCE_ICON2 = null;
            videoView.Visible = false;
            picLastFM.Visible = true;
            toolTip1.SetToolTip(lblBottom, "");
            reset = false;
            picVisualizer.Invalidate();
        }

        private void ClearAlbumArtwork()
        {
            var previousArt = RESOURCE_ALBUM_ART;
            var previousPicture = picAlbumArt.Image;

            RESOURCE_ALBUM_ART = null;
            picAlbumArt.Image = null;
            picAlbumArt.Tag = null;

            previousArt?.Dispose();

            if (previousPicture != null &&
                !ReferenceEquals(previousPicture, previousArt))
            {
                previousPicture.Dispose();
            }
        }

        private void SetAlbumArtwork(Image artwork)
        {
            if (artwork == null)
                return;

            var folder = CreateSongWorkSubfolder(
                "cover_" + Guid.NewGuid().ToString("N"));

            var outputPath = Path.Combine(folder, "album.png");

            var normalized = new Bitmap(artwork);

            try
            {
                normalized.Save(outputPath, ImageFormat.Png);
            }
            catch
            {
                normalized.Dispose();
                throw;
            }

            ClearAlbumArtwork();

            RESOURCE_ALBUM_ART = normalized;
            picAlbumArt.Tag = outputPath;

            picVisualizer.Invalidate();
        }

        public void getImage(string file)
        {
            Image artwork = null;

            try
            {
                if (string.IsNullOrWhiteSpace(file))
                {
                    using (var dialog = new OpenFileDialog
                    {
                        Filter = "Image Files|*.bmp;*.tif;*.dds;*.jpg;*.jpeg;*.gif;*.png;*.png_xbox;*.png_ps3;*.png_ps4;*.png_wii;*.tpl",
                        Title = "Select an album art image",
                        InitialDirectory = Tools.CurrentFolder
                    })
                    {
                        if (dialog.ShowDialog() != DialogResult.OK)
                            return;

                        file = dialog.FileName;
                        Tools.CurrentFolder = Path.GetDirectoryName(file);
                    }
                }

                if (!File.Exists(file))
                    return;

                var ext = Path.GetExtension(file).ToLowerInvariant();

                switch (ext)
                {
                    case ".png_ps4":
                        using (var stream = File.OpenRead(file))
                        {
                            var converter = new TextureConverter();

                            artwork = converter.ToBitmap(
                                TextureReader.ReadStream(stream), 0);
                        }
                        break;

                    case ".dds":
                    case ".png_xbox":
                    case ".png_ps3":
                    case ".png_wii":
                    case ".tpl":
                        {
                            var folder = CreateSongWorkSubfolder(
                                "art_" + Guid.NewGuid().ToString("N"));

                            var input = Path.Combine(folder, "album" + ext);
                            var output = Path.Combine(folder, "album.png");

                            File.Copy(file, input, true);

                            var converted = ext == ".png_wii" || ext == ".tpl"
                                ? Tools.ConvertWiiImage(input, output, "png", false)
                                : Tools.ConvertRBImage(input, output, "png", false);

                            if (converted && File.Exists(output))
                            {
                                artwork = Tools.NemoLoadImage(output);
                            }

                            break;
                        }

                    default:
                        artwork = Tools.NemoLoadImage(file);
                        break;
                }

                SetAlbumArtwork(artwork);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "There was an error loading album artwork:\n\n" +
                    ex.Message,
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                artwork?.Dispose();
            }
        }

        private void ChangeDifficulty_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var instrument = (Control)sender;
            var currDiff = Tools.GetDiffTag(instrument);
            var popup = new DifficultySelector(Cursor.Position, currDiff);
            popup.ShowDialog();
            instrument.Tag = popup.Difficulty;
            toolTip1.SetToolTip(instrument, popup.Tier);
            popup.Dispose();
            picVisualizer.Invalidate();
        }

        private Image GetDifficultyImage(Control instrument)
        {
           try
            {
                var difficulty = Convert.ToInt16(instrument.Tag);
                switch (difficulty)
                {
                    case 1:
                        return RESOURCE_DIFF_0;
                    case 2:
                        return RESOURCE_DIFF_1;
                    case 3:
                        return RESOURCE_DIFF_2;
                    case 4:
                        return RESOURCE_DIFF_3;
                    case 5:
                        return RESOURCE_DIFF_4;
                    case 6:
                        return RESOURCE_DIFF_5;
                    case 7:
                        return RESOURCE_DIFF_6;
                    default:
                        return RESOURCE_DIFF_NOPART;
                }
            }
            catch (Exception)
            {}
            return RESOURCE_DIFF_NOPART;
        }

        private async void btnClear_Click(object sender, EventArgs e)
        {
            if (IsSongLoadInProgress || _videoClosing)
                return;

            _loadingInput = true;

            try
            {
                await loadDefaults().ConfigureAwait(true);

                txtSong.Focus();
                picVisualizer.Invalidate();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Clear Visualizer: " + ex);
            }
            finally
            {
                _loadingInput = false;
            }
        }

        private void HandleDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.All;
        }

        private static DirectoryInfo FindWiiMetaFolder(string folder)
        {
            var directory = new DirectoryInfo(folder);

            while (directory != null)
            {
                if (directory.Name.EndsWith(
                    "_meta", StringComparison.OrdinalIgnoreCase))
                {
                    return directory;
                }

                directory = directory.Parent;
            }

            return null;
        }

        private static bool IsWiiDta(string dta)
        {
            if (!File.Exists(dta))
                return false;

            var folder = Path.GetDirectoryName(dta);

            if (FindWiiMetaFolder(folder) != null)
                return true;

            // Detect Wii DLC paths in merged song folders.
            if (Regex.IsMatch(
                File.ReadAllText(dta),
                @"dlc/[^/]+/[^/]+/content/songs/",
                RegexOptions.IgnoreCase))
            {
                return true;
            }

            return Directory.EnumerateFiles(
                folder, "*_keep.png_wii",
                SearchOption.AllDirectories).Any();
        }

        private async Task LoadWiiSong(string dta)
        {
            await loadDefaults().ConfigureAwait(true);

            picWorking.Visible = true;
            nautilus3.PlayingSongOggData = null;

            try
            {
                if (!Parser.ReadDTA(File.ReadAllBytes(dta)) ||
                    !Parser.Songs.Any())
                {
                    throw new InvalidDataException(
                        "Unable to read Wii song metadata.");
                }

                if (Parser.Songs.Count > 1)
                {
                    throw new InvalidDataException(
                        "Please select an individual Wii song, not a pack.");
                }

                var song = Parser.Songs[0];

                // Normalize Wii internal song names.
                if (!string.IsNullOrWhiteSpace(song.FilePath))
                {
                    var path = song.FilePath.Replace('\\', '/');

                    song.InternalName = path.Substring(
                        path.LastIndexOf('/') + 1);
                }

                var name = song.InternalName;

                if (string.IsNullOrWhiteSpace(name) ||
                    name == "." || name == ".." ||
                    name.IndexOfAny(
                        Path.GetInvalidFileNameChars()) >= 0)
                {
                    throw new InvalidDataException(
                        "Invalid Wii internal song name.");
                }

                var metadataRoot = Path.GetDirectoryName(dta);

                var audioBase = FindWiiAudioBase(
                    metadataRoot, name);

                if (string.IsNullOrEmpty(audioBase))
                {
                    throw new FileNotFoundException(
                        "Unable to locate the full Wii song audio.");
                }

                var mogg = audioBase + ".mogg";
                var midi = audioBase + ".mid";

                // Decode the MOGG for immediate playback.
                if (!nautilus3.DecM(File.ReadAllBytes(mogg),
                    false, false, DecryptMode.ToMemory) ||
                    nautilus3.PlayingSongOggData == null ||
                    nautilus3.PlayingSongOggData.Length == 0)
                {
                    throw new InvalidDataException(
                        "Unable to process Wii song audio.");
                }

                loadDTA();

                var workFolder = GetSongWorkFolder();

                // Convert Wii album artwork from a private copy.
                var art = Path.Combine(
                    metadataRoot, name, "gen",
                    name + "_keep.png_wii");

                if (File.Exists(art))
                {
                    getImage(art);
                }

                // Read MIDI for synchronized lyrics.
                if (File.Exists(midi) && HasMidiHeader(midi))
                {
                    try
                    {
                        var localMidi = Path.Combine(
                            workFolder, "notes.mid");

                        File.Copy(midi, localMidi, true);

                        ReadMidi(localMidi);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(
                            "Wii MIDI: " + ex.Message);

                        MIDITools.Initialize(true);
                        lblLyrics.Visible = false;
                    }
                }

                Height = maxHeight;

                await ProcessAudio().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                StopPlayback();

                nautilus3.PlayingSongOggData = null;

                ClearSongWorkFolder();

                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;

                MessageBox.Show(
                    "Error loading Wii song:\n\n" + ex.Message,
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                picWorking.Visible = false;
            }
        }
        
        private static string FindWiiAudioBase(
    string metadataRoot, string name)
        {
            // Check for a merged song folder first.
            var localBase = Path.Combine(
                metadataRoot, name, name);

            if (File.Exists(localBase + ".mogg"))
                return localBase;

            var metaFolder = FindWiiMetaFolder(metadataRoot);

            if (metaFolder == null || metaFolder.Parent == null)
                return null;

            var relativePath = metadataRoot
                .Substring(metaFolder.FullName.Length)
                .TrimStart('\\', '/');

            // Conventional _meta -> _song naming.
            var songFolderName = metaFolder.Name.Substring(
                0, metaFolder.Name.Length - 5) + "_song";

            var songFolder = Path.Combine(
                metaFolder.Parent.FullName, songFolderName);

            var expectedBase = Path.Combine(
                songFolder, relativePath, name, name);

            if (File.Exists(expectedBase + ".mogg"))
                return expectedBase;

            // Support packages with different numeric prefixes.
            var candidates = Directory.GetDirectories(
                metaFolder.Parent.FullName, "*_song")
                .Select(folder => Path.Combine(
                    folder, relativePath, name, name))
                .Where(path => File.Exists(path + ".mogg"))
                .ToList();

            if (candidates.Count > 1)
            {
                throw new InvalidDataException(
                    "Multiple matching Wii audio folders were found.");
            }

            return candidates.FirstOrDefault();
        }

        private static string FindWiiDtaFromSongFolder(string folder)
        {
            var songFolder = new DirectoryInfo(folder);

            while (songFolder != null &&
                   !songFolder.Name.EndsWith(
                       "_song", StringComparison.OrdinalIgnoreCase))
            {
                songFolder = songFolder.Parent;
            }

            if (songFolder == null || songFolder.Parent == null)
                return null;

            var selectedPath = Path.GetFullPath(folder)
                .TrimEnd('\\', '/') + "\\";

            var metaFolders = Directory.GetDirectories(
                songFolder.Parent.FullName, "*_meta");

            var matches = new List<string>();

            foreach (var metaFolder in metaFolders)
            {
                var dtaFiles = Directory.GetFiles(
                    metaFolder, "songs.dta",
                    SearchOption.AllDirectories);

                foreach (var dta in dtaFiles)
                {
                    var parser = new DTAParser();

                    if (!parser.ReadDTA(File.ReadAllBytes(dta)) ||
                        !parser.Songs.Any())
                    {
                        continue;
                    }

                    foreach (var song in parser.Songs)
                    {
                        var name = song.InternalName;

                        if (!string.IsNullOrWhiteSpace(song.FilePath))
                        {
                            var path = song.FilePath.Replace('\\', '/');

                            name = path.Substring(
                                path.LastIndexOf('/') + 1);
                        }

                        if (string.IsNullOrWhiteSpace(name) ||
                            name == "." || name == ".." ||
                            name.IndexOfAny(
                                Path.GetInvalidFileNameChars()) >= 0)
                        {
                            continue;
                        }

                        var audioBase = FindWiiAudioBase(
                            Path.GetDirectoryName(dta), name);

                        if (!string.IsNullOrEmpty(audioBase) &&
                            Path.GetFullPath(audioBase).StartsWith(
                                selectedPath,
                                StringComparison.OrdinalIgnoreCase))
                        {
                            matches.Add(dta);
                            break;
                        }
                    }
                }
            }

            if (matches.Count > 1)
            {
                throw new InvalidDataException(
                    "Multiple matching Wii metadata files were found.");
            }

            return matches.FirstOrDefault();
        }

        private async Task LoadYARGPS3Folder(string folder)
        {
            var dta = Directory.GetFiles(
                folder, "songs.dta", SearchOption.AllDirectories);

            if (dta.Length == 0)
            {
                var wiiDta = FindWiiDtaFromSongFolder(folder);

                if (!string.IsNullOrEmpty(wiiDta))
                {
                    await LoadWiiSong(wiiDta).ConfigureAwait(true);
                    return;
                }

                throw new InvalidDataException(
                    "No songs.dta file found in the selected folder.");
            }

            if (dta.Length != 1)
            {
                throw new InvalidDataException(
                    "Multiple songs.dta files found. Please select a single song.");
            }

            if (IsWiiDta(dta[0]))
            {
                await LoadWiiSong(dta[0]).ConfigureAwait(true);
                return;
            }

            await LoadRockBandDta(dta[0]).ConfigureAwait(true);
        }

        private async Task LoadRockBandDta(
            string dta,
            bool resetSong = true,
            bool allowMetadataOnly = false)
        {
            var parser = new DTAParser();

            if (!parser.ReadDTA(File.ReadAllBytes(dta)) ||
                !parser.Songs.Any())
            {
                throw new InvalidDataException(
                    "Unable to read song metadata.");
            }

            if (parser.Songs.Count != 1)
            {
                throw new InvalidDataException(
                    "Please select a single song, not a pack.");
            }

            var name = parser.Songs[0].InternalName;
            var basePath = FindRockBandAudioBase(dta, name);

            if (string.IsNullOrEmpty(basePath) && !allowMetadataOnly)
            {
                throw new FileNotFoundException(
                    "Unable to locate audio for " + name);
            }

            if (resetSong)
            {
                await loadDefaults().ConfigureAwait(true);
            }

            Parser = parser;

            if (string.IsNullOrEmpty(basePath))
            {
                loadDTA();
                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;
                return;
            }

            var folder = Path.GetDirectoryName(basePath);
            var ymogg = basePath + ".yarg_mogg";
            var mogg = basePath + ".mogg";

            isYARG = File.Exists(ymogg);

            loadDTA();

            // Prefer the appropriate platform artwork.
            var extensions = isYARG
                ? new[] { ".png_xbox", ".png_ps3" }
                : new[] { ".png_ps3", ".png_xbox" };

            var art = extensions
                .SelectMany(ext => new[]
                {
            Path.Combine(folder, "gen", name + "_keep" + ext),
            basePath + "_keep" + ext
                })
                .Concat(new[]
                {
            Path.Combine(folder, "album.png"),
            Path.Combine(folder, "album.jpg"),
            Path.Combine(folder, "album.jpeg")
                })
                .FirstOrDefault(File.Exists);

            if (!string.IsNullOrEmpty(art))
            {
                getImage(art);
            }

            // Audio
            var success = isYARG
                ? nautilus3.DecY(ymogg, DecryptMode.ToMemory)
                : nautilus3.DecM(
                    File.ReadAllBytes(mogg),
                    false, false, DecryptMode.ToMemory);

            if (!success ||
                nautilus3.PlayingSongOggData == null ||
                nautilus3.PlayingSongOggData.Length == 0)
            {
                nautilus3.PlayingSongOggData = null;

                throw new InvalidDataException(
                    "Unable to process song audio.");
            }

            // MIDI and lyrics
            ReadOptionalRockBandMidi(PrepareRockBandMidi(basePath));

            // Optional background video
            PrepareSongVideo(folder);

            Height = maxHeight;
            await ProcessAudio().ConfigureAwait(true);
        }

        private string FindRockBandAudioBase(string dta, string name)
        {
            if (string.IsNullOrWhiteSpace(name) ||
                name == "." ||
                name == ".." ||
                name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return null;
            }

            var root = Path.GetDirectoryName(dta);

            var candidates = new[]
            {
                Path.Combine(root, name, name),
                Path.Combine(root, name)
            };

            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate + ".yarg_mogg") ||
                    File.Exists(candidate + ".mogg"))
                {
                    return candidate;
                }
            }

            // Support nonstandard extracted folder structures.
            var matches = Directory.GetFiles(
                    root, name + ".mogg", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(
                    root, name + ".yarg_mogg", SearchOption.AllDirectories))
                .Select(f => Path.Combine(
                    Path.GetDirectoryName(f),
                    Path.GetFileNameWithoutExtension(f)))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (matches.Length > 1)
            {
                throw new InvalidDataException(
                    "Multiple matching audio files found for " + name);
            }

            return matches.FirstOrDefault();
        }

        private string PrepareRockBandMidi(string basePath)
        {
            var edat = basePath + ".mid.edat";
            var midi = basePath + ".mid";
            var output = Path.Combine(GetSongWorkFolder(), "notes.mid");

            if (File.Exists(edat))
            {
                try
                {
                    var rap = GetRapPath(
                        edat,
                        Path.Combine(Application.StartupPath, "bin", "raps"));

                    if (!string.IsNullOrEmpty(rap))
                    {
                        if (Tools.DecryptRetailEdat(edat, output, rap) &&
                            HasMidiHeader(output))
                        {
                            return output;
                        }
                    }
                    else
                    {
                        var contentId = GetEDATContentID(edat);
                        var shortId = GetShortContentID(contentId);

                        if (!string.IsNullOrWhiteSpace(shortId))
                        {
                            var klic = Tools.GetKLIC(shortId);

                            if (Tools.DecryptCustomEdat(edat, output, klic) &&
                                HasMidiHeader(output))
                            {
                                return output;
                            }
                        }

                        Tools.DeleteFile(output);

                        // Try the standard C3 custom encryption.
                        if (Tools.DecryptCustomEdat(edat, output) &&
                            HasMidiHeader(output))
                        {
                            return output;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(
                        "Visualizer EDAT decryption: " + ex.Message);
                }
            }

            Tools.DeleteFile(output);

            // Fall back to an unencrypted MIDI.
            if (HasMidiHeader(midi))
            {
                File.Copy(midi, output, true);
                return output;
            }

            return null;
        }

        private void ReadOptionalRockBandMidi(string midi)
        {
            if (string.IsNullOrEmpty(midi) ||
                !HasMidiHeader(midi))
            {
                return;
            }

            try
            {
                ReadMidi(midi);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Rock Band MIDI: " + ex.Message);

                MIDITools.Initialize(true);
                lblLyrics.Visible = false;
            }
        }

        private static bool HasMidiHeader(string path)
        {
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    return stream.Length >= 14 &&
                           stream.ReadByte() == 'M' &&
                           stream.ReadByte() == 'T' &&
                           stream.ReadByte() == 'h' &&
                           stream.ReadByte() == 'd';
                }
            }
            catch
            {
                return false;
            }
        }

        string GetRapPath(string edatPath, string rapFolder)
        {
            using (FileStream fs = File.OpenRead(edatPath))
            {
                NPD npd = NPD.ReadNew(fs);

                if (npd.Magic != 0x4E504400)
                    return null;

                string contentId = npd.ContentID.TrimEnd('\0').Trim();

                string rapPath = Path.Combine(
                    rapFolder,
                    contentId + ".rap");

                return File.Exists(rapPath) ? rapPath : null;
            }
        }

        string GetEDATContentID(string edat)
        {
            using (FileStream fs = File.OpenRead(edat))
            {
                NPD npd = NPD.ReadNew(fs);

                if (npd.Magic != 0x4E504400)
                    return null;

                return npd.ContentID.TrimEnd('\0').Trim();
            }
        }

        private string GetShortContentID(string contentID)
        {
            if (string.IsNullOrWhiteSpace(contentID))
                return null;

            return contentID.Substring(contentID.LastIndexOf('-') + 1)
                .TrimEnd('\0').Trim();
        }
        
        private async Task PlayFnFSong(string m4a)
        {
            await PlayFNFFolder(m4a).ConfigureAwait(true);
        }

        private Task QueueVlcOperation(Action operation)
        {
            lock (_vlcQueueLock)
            {
                _vlcQueue = _vlcQueue.ContinueWith(
                    previous =>
                    {
                        try
                        {
                            operation();
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine("LibVLC: " + ex);
                        }
                    },
                    CancellationToken.None,
                    TaskContinuationOptions.None,
                    TaskScheduler.Default);

                return _vlcQueue;
            }
        }


        private async void Visualizer_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                var files = e.Data?.GetData(
                    DataFormats.FileDrop) as string[];

                if (files == null || files.Length == 0)
                    return;

                await LoadInputAsync(files[0]).ConfigureAwait(true);
            }
            catch { }
        }

        private bool _loadingInput;

        private bool IsSongLoadInProgress =>
            _loadingInput ||
            uploader.IsBusy;

        private async Task LoadInputAsync(string file)
        {
            if (string.IsNullOrWhiteSpace(file))
                return;

            if (_videoClosing)
                return;

            if (IsSongLoadInProgress)
            {
                MessageBox.Show(
                    "Please wait until the current song finishes loading.",
                    Text, MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                return;
            }

            _loadingInput = true;

            try
            {
                file = Path.GetFullPath(file);

                bool isFolder = Directory.Exists(file);

                if (!isFolder && !File.Exists(file))
                {
                    throw new FileNotFoundException(
                        "The specified file could not be found.", file);
                }

                Tools.CurrentFolder = isFolder
                    ? file
                    : Path.GetDirectoryName(file);
                if (isFolder)
                {
                    if (IsFortniteFolder(file))
                    {
                        await PlayFNFFolder(file).ConfigureAwait(true);
                        return;
                    }

                    var m4a = Directory.GetFiles(
                        file, "*.m4a", SearchOption.TopDirectoryOnly)
                        .FirstOrDefault(f =>
                            !Path.GetFileName(f).Equals(
                                "preview.m4a",
                                StringComparison.OrdinalIgnoreCase));

                    if (!string.IsNullOrEmpty(m4a))
                    {
                        await PlayFnFSong(m4a).ConfigureAwait(true);
                        return;
                    }

                    var ini = Path.Combine(file, "song.ini");

                    if (File.Exists(ini))
                    {
                        if (Directory.Exists(Path.Combine(file, "Content")))
                        {
                            await PlayGHWTDEFolder(ini).ConfigureAwait(true);
                        }
                        else
                        {
                            await PlayCHFolder(file).ConfigureAwait(true);
                        }

                        return;
                    }

                    var ps4Songs = Directory.GetFiles(
                    file, "*.songdta_ps4", SearchOption.AllDirectories);

                    if (ps4Songs.Length > 0)
                    {
                        if (ps4Songs.Length != 1)
                        {
                            throw new InvalidDataException(
                                "Please select an individual RB4 song folder.");
                        }

                        await loadPS4Files(ps4Songs[0]).ConfigureAwait(true);
                        return;
                    }

                    await LoadYARGPS3Folder(file).ConfigureAwait(true);
                    return;
                }

                if (RockRevolutionSong.IsSongFile(file))
                {
                    await LoadRockRevolution(file).ConfigureAwait(true);
                    return;
                }
                var ext = Path.GetExtension(file).ToLowerInvariant();
                var exts = new List<string> { ".jpg", ".bmp", ".tif", ".dds", ".gif", ".tpl", ".png", ".jpeg", ".png_xbox", ".png_ps3", ".png_ps4", ".png_wii" };
                var isImage = exts.Contains(ext);

                if (isImage)
                {
                    getImage(file);
                }
                else
                {
                    try
                    {
                        if (VariousFunctions.ReadFileType(file) == XboxFileType.STFS)
                        {
                            var package = new STFSPackage(file);
                            if (!package.ParseSuccess) return;
                            if (package.Header.TitleID == (uint)1514538961)
                            {
                                package.CloseIO();
                                await ExtractPowerGig(file).ConfigureAwait(true);
                                return;
                            }
                            else if (package.Header.TitleID == (uint)1296435155)
                            {
                                await ExtractBandFuse(package).ConfigureAwait(true);
                                return;
                            }
                            else if (package.Header.TitleID == 0x41560844)
                            {
                                package.CloseIO();
                                await ExtractPlayDJHero(file, false).ConfigureAwait(true);
                                return;
                            }
                            else if (package.Header.TitleID == 0x4156087F)
                            {
                                package.CloseIO();
                                await ExtractPlayDJHero(file, true).ConfigureAwait(true);
                                return;
                            }
                            else // Assume Harmonix game
                            {
                                await loadCON(file, package).ConfigureAwait(true);
                            }
                        }
                        else if (Path.GetExtension(file.ToLowerInvariant()) == ".pkg" || Path.GetExtension(file.ToLowerInvariant()) == ".fpkg")
                        {
                            if (Tools.GetPkgType(file) == PkgType.PS3)
                            {
                                await ExtractPS3PKG(file).ConfigureAwait(true);
                            }
                            else if (Tools.GetPkgType(file) == PkgType.PS4)
                            {
                                await ExtractPS4PKG(file).ConfigureAwait(true);
                            }
                        }
                        else if (ext == ".sng" || ext == ".yargsong")
                        {
                            await ExtractSNG(file).ConfigureAwait(true);
                        }
                        else if (Path.GetExtension(file.ToLowerInvariant()) == ".psarc" || Path.GetExtension(file.ToLowerInvariant()) == ".dat")
                        {
                            await ExtractPsArc(file).ConfigureAwait(true);
                        }
                        else if (Path.GetExtension(file).ToLowerInvariant() == ".txt" && UltraStarReader.IsUltraStarFile(file))
                        {
                            await PlayUltraStarDeluxe(file).ConfigureAwait(true);
                        }
                        else if (Path.GetExtension(file.ToLowerInvariant()) == ".xml")
                        {
                            await ExtractXMA(file).ConfigureAwait(true);
                        }
                        else if (Path.GetExtension(file.ToLowerInvariant()) == ".dpo")
                        {
                            await LoadGuitarPraise(file).ConfigureAwait(true);
                        }
                        else if (Path.GetExtension(file.ToLowerInvariant()) == ".fnf")
                        {
                            await PlayFNFFolder(file).ConfigureAwait(true);
                        }
                        else if (Path.GetExtension(file.ToLowerInvariant()) == ".m4a")
                        {
                            await PlayFnFSong(file).ConfigureAwait(true);
                        }
                        else if (Path.GetExtension(file.ToLowerInvariant()) == ".songdta_ps4")
                        {
                            await loadPS4Files(file).ConfigureAwait(true);
                        }
                        else if (Path.GetFileName(file).ToLowerInvariant() == "song.ini")
                        {
                            //check if it's GHWT:DE format
                            if (Directory.Exists(Path.GetDirectoryName(file) + "\\Content\\"))
                            {
                                await PlayGHWTDEFolder(file).ConfigureAwait(true);
                            }
                            else
                            {
                                await PlayCHFolder(Path.GetDirectoryName(file)).ConfigureAwait(true);
                            }
                        }
                        else if (Path.GetFileName(file).ToLowerInvariant() == "songs.dta")
                        {
                            if (IsWiiDta(file))
                            {
                                await LoadWiiSong(file).ConfigureAwait(true);
                                return;
                            }

                            await LoadRockBandDta(file, true, true).ConfigureAwait(true);
                        }
                        else
                        {
                            MessageBox.Show("That's not a valid file\nTry again", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("There was an error accessing that file\nThe error says:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "There was an error accessing that file.\n\n" +
                    ex.Message,
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                _loadingInput = false;
            }
        }



        private async Task PlayUltraStarDeluxe(string file)
        {
            await loadDefaults().ConfigureAwait(true);

            if (!UltraStarReader.IsUltraStarFile(file))
                return;

            var usSong = UltraStarReader.ReadSong(file);

            if (usSong == null)
                return;

            bool hasStems = File.Exists(usSong.VocalsFile) &&
                            File.Exists(usSong.InstrumentalFile);

            var audio = hasStems
                ? usSong.InstrumentalFile
                : usSong.AudioFile;

            if (!File.Exists(audio))
                return;

            var ext = Path.GetExtension(audio);

            var song = new SongData
            {
                Name = usSong.Title,
                Artist = usSong.Artist,
                ChartAuthor = usSong.Charter,
                Album = usSong.Album,
                YearReleased = usSong.Year,
                Genre = usSong.Genre,
                Length = GetLocalAudioLength(audio),
                FilePath = audio,
                VideoStartTime = (int)Math.Round(-usSong.VideoGap * 1000.0),
                Source = "UltraStar Deluxe"
            };

            if (song.Length <= 0)
                return;
            
            Parser.Songs = new List<SongData> { song };
            loadDTA();

            if (File.Exists(usSong.CoverFile))
            {
                getImage(usSong.CoverFile);
            }

            var temp = CreateSongWorkSubfolder("ultrastar");
            var tempMIDI = Path.Combine(temp, "notes.mid");
            UltraStarReader.CreateMidi(usSong, tempMIDI);
            MIDITools.ReadMIDIFile(tempMIDI, 170, true);
            try
            {
                if (MIDITools.LyricsVocals.Lyrics.Any() || MIDITools.PhrasesVocals.Phrases.Any())
                {
                    lblLyrics.Visible = true;
                }
                else
                {
                    lblLyrics.Visible = false;
                }
            }
            catch
            {
                lblLyrics.Visible = false;
            }

            var tempInstrumental = Path.Combine(temp, "backing" + Path.GetExtension(usSong.InstrumentalFile));
            var tempVocals = Path.Combine(temp, "vocals" + Path.GetExtension(usSong.VocalsFile));
            var tempBacking = Path.Combine(temp, "backing" + Path.GetExtension(usSong.AudioFile));
            if (hasStems)
            {
                File.Copy(usSong.InstrumentalFile, tempInstrumental, true);
                File.Copy(usSong.VocalsFile, tempVocals, true);
            }
            else
            {
                File.Copy(usSong.AudioFile, tempBacking, true);
            }                                   
            
            Height = maxHeight;
            picPlayPause.Cursor = Cursors.Hand;
            picStop.Cursor = Cursors.Hand;
            PlaybackSeconds = picPreview.Tag.ToString() == "preview" ? 30.0 : 0.0;
            isMP3 = false;
            isOgg = false;
            isWAV = false;
            switch (ext)
            {
                case ".mp3":
                    {
                        isMP3 = true;
                        if (hasStems)
                        {
                            mp3Files = new[] { tempInstrumental, tempVocals };
                        }
                        else
                        {
                            mp3Files = new[] { tempBacking };
                        }
                    }                    
                    break;
                case ".ogg":
                    {
                        isOgg = true;
                        if (hasStems)
                        {
                            oggFiles = new[] { tempInstrumental, tempVocals };
                        }
                        else
                        {
                            oggFiles = new[] { tempBacking };
                        }
                    }
                    break;
                case ".wav":
                    {
                        isWAV = true;
                        if (hasStems)
                        {
                            wavFiles = new[] { tempInstrumental, tempVocals };
                        }
                        else
                        {
                            wavFiles = new[] { tempBacking };
                        }
                    }
                    break;
            }
            await StartPlayback().ConfigureAwait(true);
        }

        private int GetLocalAudioLength(string audio)
        {
            if (!File.Exists(audio))
                return 0;

            InitBass();

            if (!BASS_INIT)
                return 0;

            var stream = Bass.BASS_StreamCreateFile(
                audio,
                0L,
                0L,
                BASSFlag.BASS_STREAM_DECODE |
                BASSFlag.BASS_SAMPLE_FLOAT);

            if (stream == 0)
                return 0;

            try
            {
                var length = Bass.BASS_ChannelGetLength(stream);

                if (length <= 0)
                    return 0;

                return (int)Math.Round(
                    Bass.BASS_ChannelBytes2Seconds(stream, length) * 1000.0);
            }
            finally
            {
                Bass.BASS_StreamFree(stream);
            }
        }

        private bool TryPrepareDJHeroAudio(string fsb, SongData song)
        {
            if (!File.Exists(fsb))
                return false;

            InitBass();

            if (!BASS_INIT)
                return false;

            int stream = 0;

            try
            {
                stream = BASS_VGMSTREAM_StreamCreate(
                    fsb,
                    BASSFlag.BASS_STREAM_DECODE |
                    BASSFlag.BASS_SAMPLE_FLOAT);

                if (stream == 0)
                    return false;

                var info = Bass.BASS_ChannelGetInfo(stream);

                if (info == null || info.chans != 6)
                    return false;

                var length = Bass.BASS_ChannelGetLength(stream);

                if (length <= 0)
                    return false;

                song.Length = (int)Math.Round(
                    Bass.BASS_ChannelBytes2Seconds(stream, length) * 1000.0);

                song.ChannelsTotal = 6;

                song.ChannelsVocals = 2;
                song.ChannelsVocalsStart = 0;

                song.ChannelsCrowd = 2;
                song.ChannelsCrowdStart = 4;

                song.AttenuationValues = "0 0 0 0 0 0";
                song.OriginalAttenuationValues = song.AttenuationValues;
                song.PanningValues = "-1 1 -1 1 -1 1";

                djHeroAudioPath = fsb;

                BassStream = stream;
                stream = 0;

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("DJ Hero native decoder: " + ex.Message);
                return false;
            }
            finally
            {
                if (stream != 0)
                    Bass.BASS_StreamFree(stream);
            }
        }

        private async Task FinishDJHeroLoad(SongData song)
        {
            Parser.Songs = new List<SongData> { song };

            lblSongLength.Text = Parser.GetSongDuration(
                song.Length.ToString(CultureInfo.InvariantCulture));

            txtTime.Text = lblSongLength.Text;
            txtAlbum.Text = song.Album;
            txtArtist.Text = song.Artist;
            txtSong.Text = song.Name;

            Height = maxHeight;
            picPlayPause.Cursor = Cursors.Hand;
            picStop.Cursor = Cursors.Hand;

            if (!string.IsNullOrEmpty(djHeroAudioPath))
                updatePlaybackInstruments();

            await StartPlayback().ConfigureAwait(true);
        }

        private async Task ExtractPlayDJHero(string file, bool doDJHero2)
        {
            await loadDefaults().ConfigureAwait(true);
            picWorking.Visible = true;

            var path = CreateSongWorkSubfolder("djhero") + "\\";

            var xPackage = new STFSPackage(file);
            if (!xPackage.ParseSuccess)
            {
                MessageBox.Show("There was an error parsing that file\nTry again", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                picWorking.Visible = false;
                return;
            }

            var trackListing = path + "tracklisting.xml";
            var setListing = path + "setlisting.xml";
            var manifest = path + "manifest.xml";
            var img = path + "albumart.img";
            var fsb = path + "audio.fsb";
            string artPath = "";
            string dlcFolder = "";
            List<DJHeroTrack> tracks = new List<DJHeroTrack>();
            var album = xPackage.Header.Title_Display;

            try
            {
                //extract manifest file first
                var xFile = xPackage.GetFile("DLC.MANIFEST");
                if (xFile != null)
                {
                    if (!xFile.ExtractToFile(manifest))
                    {
                        MessageBox.Show("Error extracting the Manifest file\nCan't play that file", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        xPackage.CloseIO();
                        picWorking.Visible = false;
                        return;
                    }
                }

                using (StreamReader reader = new StreamReader(manifest))
                {
                    string pattern = @"<FolderLocation>DLC/([^/]+)/";
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        // Check if the line contains <FolderLocation>
                        if (line.Contains("<FolderLocation>"))
                        {
                            // Match the line with the regex pattern
                            Match match = Regex.Match(line, pattern);
                            if (match.Success)
                            {
                                dlcFolder = match.Groups[1].Value; // Group 1 contains the "e000002" part
                                break; // Exit the loop as we've found the value
                            }
                        }
                    }
                }

                //extract set listing XML file (DJ Hero 1)
                if (!doDJHero2)
                {
                    xFile = xPackage.GetFile("DLC/" + dlcFolder + "/SetListing.xml");
                    if (xFile != null)
                    {
                        if (!xFile.ExtractToFile(setListing))
                        {
                            MessageBox.Show("Error extracting the SetListing.xml file", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                        else
                        {
                            using (var reader = new StreamReader(setListing, Encoding.GetEncoding("iso-8859-1")))
                            {
                                XDocument doc = XDocument.Load(reader);

                                // Extract the value of <ArtName> which is the path to the album art file
                                artPath = doc.Descendants("ArtName").FirstOrDefault()?.Value;
                            }
                        }
                    }
                }

                //extract track listing XML file
                xFile = xPackage.GetFile("DLC/" + dlcFolder + "/TrackListing.xml");
                if (xFile != null)
                {
                    if (!xFile.ExtractToFile(trackListing))
                    {
                        MessageBox.Show("Error extracting the TrackListing.xml file\nCan't play that file", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        xPackage.CloseIO();
                        picWorking.Visible = false;
                        return;
                    }
                }
                                
                using (var reader = new StreamReader(trackListing, Encoding.GetEncoding("iso-8859-1")))
                {
                    XDocument doc = XDocument.Load(reader);
                    
                    tracks = doc.Descendants("Track").Select(track => new DJHeroTrack
                    {
                        IDTag = track.Element("IDTag")?.Value,
                        FolderLocation = track.Element("FolderLocation")?.Value,
                        MixArtists = track.Elements("MixArtist")
                                              .Select(artist => artist.Value.Replace("STR_DLC_", "").Replace("STR_", "").Replace("ARTIST_", "").Replace("Artist_", ""))
                                              .ToList(),
                        MixNames = track.Elements("MixName")
                                             .Select(name => name.Value.Replace("STR_DLC_", "").Replace("STR_", "").Replace("TRACK_", "").Replace("Track_", ""))
                                             .ToList()
                    })
                        .Where(item => item.IDTag != null && item.FolderLocation != null)
                        .ToList();
                }

                if (!string.IsNullOrEmpty(artPath) && !doDJHero2)
                {
                    //extract album art IMG file
                    xFile = xPackage.GetFile(artPath + ".img");
                    if (xFile != null)
                    {
                        if (!xFile.ExtractToFile(img))
                        {
                            MessageBox.Show("Error extracting the album art file", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                        else
                        {
                            var djherotools = new DJHeroIMGTools();
                            if (!djherotools.ImgToDDS(img))
                            {
                                MessageBox.Show("Error converting the album art file", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                            else
                            {
                                getImage(img.Replace(".img", ".dds"));
                            }
                        }
                    }
                }                

                var selector = new DJHeroTrackSelector(tracks);
                selector.ShowDialog();
                var trackIndex = selector.SelectedIndex;

                if (trackIndex == -1)
                {
                    MessageBox.Show("Error selecting track to play, can't continue", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    xPackage.CloseIO();
                    picWorking.Visible = false;
                    return;
                }

                //extract audio file
                var audioPath = doDJHero2 ? tracks[trackIndex].FolderLocation + "/DJ.fsb" : tracks[trackIndex].FolderLocation + "/SinglePlayer/Medium/AudioTrack_Main.fsb";
                xFile = xPackage.GetFile(audioPath);
                if (xFile != null)
                {
                    if (!xFile.ExtractToFile(fsb))
                    {
                        MessageBox.Show("Error extracting the audio file, can't continue", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        xPackage.CloseIO();
                        picWorking.Visible = false;
                        return;
                    }
                }
                xPackage.CloseIO();

                var song = new SongData
                {
                    Album = album,
                    Artist = string.Join(", ", tracks[trackIndex].MixArtists),
                    Name = string.Join(", ", tracks[trackIndex].MixNames)
                };

                if (!TryPrepareDJHeroAudio(fsb, song))
                {
                    MessageBox.Show(
                        "Unable to decode DJ Hero audio.",
                        Text,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    picWorking.Visible = false;
                    return;
                }

                await FinishDJHeroLoad(song).ConfigureAwait(true);

                picWorking.Visible = false;
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show("There was an unexpected error\nThe error says: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            xPackage.CloseIO();
            picWorking.Visible = false;
        }               

        private async Task loadPS4Files(
            string file, bool resetSong = true)
        {
            if (resetSong)
            {
                await loadDefaults().ConfigureAwait(true);
            }

            var dtaBytes = File.ReadAllBytes(file);
            using (MemoryStream ms = new MemoryStream(dtaBytes))
            {
                var ps4Data = new SongDataReader(ms);
                var songData = ps4Data.Read();

                Parser = new DTAParser();
                Parser.Songs = new List<SongData>();
                var song = new SongData();
                song.Initialize();
                song.SongId = (int)songData.SongId;
                song.GameVersion = songData.Version;
                song.PreviewStart = (int)songData.PreviewStart;
                song.PreviewEnd = (int)songData.PreviewEnd;
                song.Name = songData.Name;
                song.Artist = songData.Artist;
                song.Album = songData.AlbumName;
                song.YearReleased = songData.AlbumYear;
                song.TrackNumber = songData.AlbumTrackNumber;
                song.Genre = Parser.doGenre(songData.Genre, false);
                song.RawGenre = songData.Genre;
                song.Length = (int)songData.SongLength;
                song.GuitarDiff = Parser.GuitarDiff((int)songData.GuitarRank);
                song.BassDiff = Parser.BassDiff((int)songData.BassRank);
                song.DrumsDiff = Parser.DrumDiff((int)songData.DrumRank);
                song.VocalsDiff = Parser.VocalsDiff((int)songData.VocalsRank);
                song.BandDiff = Parser.BandDiff((int)songData.BandRank);
                song.KeysDiff = Parser.KeysDiff((int)songData.KeysRank);
                song.ProKeysDiff = Parser.ProKeysDiff((int)songData.RealKeysRank);
                song.Master = !songData.Cover;
                song.VocalParts = songData.VocalParts;
                song.ShortName = songData.Shortname;
                song.Source = songData.GameOrigin;          
                Parser.Songs.Add(song);
            }

            loadDTA();

            var basePath = Path.Combine(
    Path.GetDirectoryName(file),
    Path.GetFileNameWithoutExtension(file));

            // Artwork
            var art = new[]
            {
    basePath + ".png_ps4",
    basePath + ".png",
    basePath + ".jpg"
}.FirstOrDefault(File.Exists);

            if (!string.IsNullOrEmpty(art))
            {
                getImage(art);
            }

            // MIDI and lyrics
            var rb4midi = basePath + ".rbmid_ps4";

            var rb3midi = Path.Combine(
                GetSongWorkFolder(), "notes.mid");

            try
            {
                if (File.Exists(rb4midi))
                {
                    using (var input = File.OpenRead(rb4midi))
                    {
                        var rb4mid = RBMidReader.ReadStream(input);

                        if (rb4mid != null)
                        {
                            var rb3mid = RBMidConverter.ToMid(rb4mid);

                            if (rb3mid != null)
                            {
                                using (var output = File.Create(rb3midi))
                                {
                                    MidiFileWriter.WriteSMF(rb3mid, output);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "RB4 MIDI conversion: " + ex.Message);
            }

            // Fall back to an existing standard MIDI.
            if (!HasMidiHeader(rb3midi))
            {
                var existingMidi = basePath + ".mid";

                if (HasMidiHeader(existingMidi))
                {
                    File.Copy(existingMidi, rb3midi, true);
                }
            }

            ReadOptionalRockBandMidi(rb3midi);
            var mogg = basePath + ".mogg";
            var moggDTA = basePath + ".mogg.dta";

            if (!File.Exists(mogg) || !File.Exists(moggDTA))
            {
                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;
                return;
            }

            var sr = new StreamReader(moggDTA);
            try
            {
                while (sr.Peek() >= 0)
                {
                    var line = sr.ReadLine();
                    if (line.Contains("(tracks"))
                    {
                        var o = 0;
                        var c = 0;
                        while (!string.IsNullOrEmpty(line.Trim()))
                        {
                            line = sr.ReadLine();
                            o += line.Count(a => a == '(');
                            c += line.Count(a => a == ')');
                            if (o == c) break;

                            if (line.ToLowerInvariant().Contains("drum"))
                            {
                                if (!line.Contains(")"))
                                {                                    
                                    line = sr.ReadLine();
                                    if (string.IsNullOrEmpty(line.Trim()))
                                    {
                                        line = sr.ReadLine();
                                    }
                                }
                                Parser.Songs[0].ChannelsDrums += Parser.getChannels(line, "drum");
                                Parser.Songs[0].ChannelsDrumsStart = 0;
                                o += line.Count(a => a == '(');
                                c += line.Count(a => a == ')');
                            }
                            else if (line.ToLowerInvariant().Contains("bass"))
                            {
                                if (!line.Contains(")"))
                                {                                   
                                    line = sr.ReadLine();
                                    if (string.IsNullOrEmpty(line.Trim()))
                                    {
                                        line = sr.ReadLine();
                                    }
                                }
                                Parser.Songs[0].ChannelsBass = Parser.getChannels(line, "bass");
                                Parser.Songs[0].ChannelsBassStart = Parser.getChannelsStart(line, "bass");
                                o += line.Count(a => a == '(');
                                c += line.Count(a => a == ')');
                            }
                            else if (line.ToLowerInvariant().Contains("guitar"))
                            {
                                if (!line.Contains(")"))
                                {
                                    line = sr.ReadLine();
                                    if (string.IsNullOrEmpty(line.Trim()))
                                    {
                                        line = sr.ReadLine();
                                    }
                                }
                                Parser.Songs[0].ChannelsGuitar = Parser.getChannels(line, "guitar");
                                Parser.Songs[0].ChannelsGuitarStart = Parser.getChannelsStart(line, "guitar");
                                o += line.Count(a => a == '(');
                                c += line.Count(a => a == ')');
                            }                            
                            else if (line.ToLowerInvariant().Contains("vocals"))
                            {
                                if (!line.Contains(")"))
                                {
                                    line = sr.ReadLine();
                                    if (string.IsNullOrEmpty(line.Trim()))
                                    {
                                        line = sr.ReadLine();
                                    }
                                }
                                Parser.Songs[0].ChannelsVocals = Parser.getChannels(line, "vocals");
                                Parser.Songs[0].ChannelsVocalsStart = Parser.getChannelsStart(line, "vocals");
                                o += line.Count(a => a == '(');
                                c += line.Count(a => a == ')');
                            }
                            else if (line.ToLowerInvariant().Contains("fake"))
                            {
                                if (!line.Contains(")"))
                                {
                                    line = sr.ReadLine();
                                    if (string.IsNullOrEmpty(line.Trim()))
                                    {
                                        line = sr.ReadLine();
                                    }
                                }                                
                                o += line.Count(a => a == '(');
                                c += line.Count(a => a == ')');
                            }
                        }
                    }
                    else if (line.Contains("pans"))
                    {
                        if (!line.Contains(")"))
                        {
                            line = sr.ReadLine();
                        }
                        Parser.Songs[0].PanningValues = line.Replace("(", "").Replace(")", "").Replace("'", "").Replace("pans", "");
                    }
                    else if (line.Contains("vols"))
                    {
                        if (!line.Contains(")"))
                        {
                            line = sr.ReadLine();
                        }
                        Parser.Songs[0].AttenuationValues = line.Replace("(", "").Replace(")", "").Replace("'", "").Replace("vols", "");
                        Parser.Songs[0].OriginalAttenuationValues = Parser.Songs[0].AttenuationValues;
                    }                    
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error processing that .mogg.dta file:\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                sr.Dispose();
                return;
            }
            sr.Dispose();

            if (!nautilus3.DecM(
                File.ReadAllBytes(mogg),
                false, false, DecryptMode.ToMemory) ||
            nautilus3.PlayingSongOggData == null ||
            nautilus3.PlayingSongOggData.Length == 0)
            {
                nautilus3.PlayingSongOggData = null;

                throw new InvalidDataException(
                    "Unable to process RB4 audio.");
            }

            Height = maxHeight;

            updatePlaybackInstruments();

            await ProcessAudio().ConfigureAwait(true);
        }

        private bool ExtractBandFuseAssets(STFSPackage container, string temp)
        {
            var songsFolder = container.GetFolder("songs");

            if (songsFolder == null)
                return false;

            var artistFolder = songsFolder.xGetFolders()
                .FirstOrDefault();

            if (artistFolder == null)
                return false;

            var songFolder = artistFolder.xGetFolders()
                .FirstOrDefault();

            if (songFolder == null)
                return false;

            // Extract chart and album artwork
            foreach (var file in songFolder.xGetFiles())
            {
                switch (file.Name.ToLowerInvariant())
                {
                    case "fused.rif":
                        file.ExtractToFile(
                            Path.Combine(temp, "fused.rif"));
                        break;

                    case "album.xpr":
                        file.ExtractToFile(
                            Path.Combine(temp, "album.xpr"));
                        break;
                }
            }

            // Map original stem folders to cPlayer filenames
            var stemNames = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase)
                {
                    { "back",  "backing.clt" },
                    { "bass",  "bass.clt" },
                    { "drums", "drums.clt" },
                    { "gtr1",  "guitar_1.clt" },
                    { "gtr2",  "guitar_2.clt" },
                    { "vox",   "vocals.clt" }
                };

            foreach (var folder in songFolder.xGetFolders())
            {
                if (folder.Name.Equals("gamestems",
                    StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var stemFolder in folder.xGetFolders())
                    {
                        string outputName;

                        if (!stemNames.TryGetValue(
                            stemFolder.Name, out outputName))
                            continue;

                        foreach (var file in stemFolder.xGetFiles())
                        {
                            if (!file.Name.Equals("audio.clt",
                                StringComparison.OrdinalIgnoreCase))
                                continue;

                            file.ExtractToFile(
                                Path.Combine(temp, outputName));

                            break;
                        }
                    }
                }
            }

            return File.Exists(Path.Combine(temp, "fused.rif")) &&
                   Directory.GetFiles(temp, "*.clt").Any();
        }

        private static int BandFuseDifficulty(int intensity)
        {
            intensity = Math.Max(0, Math.Min(5, intensity));

            return (int)Math.Round(intensity * 7.0 / 5.0);
        }

        private async Task ExtractBandFuse(STFSPackage package)
        {
            try
            {
                string workspace;

                try
                {
                    await loadDefaults().ConfigureAwait(true);

                    picWorking.Visible = true;

                    workspace =
                        CreateSongWorkSubfolder("bandfuse");

                    if (!package.ParseSuccess ||
                        package.Header.TitleID != 1296435155u)
                    {
                        throw new InvalidDataException(
                            "Invalid BandFuse package.");
                    }

                    if (!ExtractBandFuseAssets(package, workspace))
                    {
                        throw new InvalidDataException(
                            "Unable to extract BandFuse assets.");
                    }
                }
                finally
                {
                    package.CloseIO();
                }

                var rif = Path.Combine(workspace, "fused.rif");

                var bf = BandFuseConverter.ReadSongMetadata(rif);

                if (bf == null)
                {
                    throw new InvalidDataException(
                        "Unable to read BandFuse metadata.");
                }

                var song = new SongData();
                song.Initialize();

                song.Name = bf.Title;
                song.Artist = bf.Artist;
                song.ChartAuthor = "Realta Entertainment";
                song.Album = bf.Album;
                song.YearReleased = bf.Year;
                song.Length = bf.LengthMs;
                song.PreviewStart = 30000;
                song.Multitrack = true;

                song.GuitarDiff = BandFuseDifficulty(
                    (int)bf.GuitarIntensity);

                song.BassDiff = BandFuseDifficulty(
                    (int)bf.BassIntensity);

                song.VocalsDiff = BandFuseDifficulty(
                    (int)bf.VoxIntensity);

                song.Genre = string.Join(" | ",
                    (bf.Genres ?? Array.Empty<string>())
                    .Select(g =>
                        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(
                            g.ToLowerInvariant()
                             .Replace("tags", "")
                             .Replace("tag", "")
                             .Replace("genres", "")
                             .Replace(".", "")
                             .Trim()))
                    .Where(g => !string.IsNullOrWhiteSpace(g))
                    .Distinct());

                Parser.Songs = new List<SongData> { song };

                var midi = Path.Combine(workspace, "notes.mid");

                cltFiles = Directory.GetFiles(workspace, "*.clt");

                if (!cltFiles.Any())
                {
                    throw new InvalidDataException(
                        "No BandFuse audio files found.");
                }

                // Prepare reusable audio factories and vocal MIDI.
                bandFuseFactories = await Task.Run(() =>
                {
                    var factories = cltFiles.ToDictionary(
                        f => f,
                        f => BandFuseAudio.PrepareStreamFactory(f),
                        StringComparer.OrdinalIgnoreCase);

                    BandFuseConverter.ConvertBandFuseMidi(
                        rif, midi, 0);

                    return factories;

                }).ConfigureAwait(true);

                isBandFuse = true;

                song.ChannelsDrums = File.Exists(
                    Path.Combine(workspace, "drums.clt")) ? 2 : 0;

                song.ChannelsBass = File.Exists(
                    Path.Combine(workspace, "bass.clt")) ? 2 : 0;

                song.ChannelsGuitar = File.Exists(
                    Path.Combine(workspace, "guitar_1.clt")) ? 2 : 0;

                song.ChannelsKeys = File.Exists(
                    Path.Combine(workspace, "guitar_2.clt")) ? 2 : 0;

                song.ChannelsVocals = File.Exists(
                    Path.Combine(workspace, "vocals.clt")) ? 2 : 0;

                ReadOptionalGameLyrics(song, midi);

                loadDTA();

                var xpr = Path.Combine(workspace, "album.xpr");
                var art = Path.Combine(workspace, "album.png");

                if (File.Exists(xpr) &&
                    GameTexture.ConvertToPng(xpr, art))
                {
                    getImage(art);
                }
                else
                {
                    await DownloadAlbumArt(new ArtworkRequest
                    {
                        Album = song.Album,
                        TrackTitle = song.Name,
                        Artist = song.Artist,
                        ReleaseYear = song.YearReleased
                    }).ConfigureAwait(true);
                }

                Height = maxHeight;
                picPlayPause.Cursor = Cursors.Hand;
                picStop.Cursor = Cursors.Hand;

                if (picAutoPlay.Tag.ToString() == "autoplay" ||
                    exportBandFuseAudio.Checked)
                {
                    await StartPlayback().ConfigureAwait(true);
                }
            }
            catch
            {
                StopPlayback();

                bandFuseFactories.Clear();

                ClearSongWorkFolder();

                isBandFuse = false;

                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;

                throw;
            }
            finally
            {
                picWorking.Visible = false;
            }
        }

        private async Task PlayFNFFolder(
            string input, bool resetSong = true)
        {
            if (resetSong)
            {
                await loadDefaults().ConfigureAwait(true);
            }

            picWorking.Visible = true;

            try
            {
                var folder = Directory.Exists(input)
                    ? input
                    : Path.GetDirectoryName(input);

                var fnf = Path.Combine(folder, "song.fnf");
                var ini = Path.Combine(folder, "song.ini");

                // Prefer the dedicated Fortnite metadata.
                var metadata = File.Exists(fnf) ? fnf : ini;

                if (!File.Exists(metadata) ||
                    !Parser.ReadINIFile(metadata) ||
                    !Parser.Songs.Any())
                {
                    throw new InvalidDataException(
                        "Could not read Fortnite song metadata.");
                }

                var song = Parser.Songs[0];

                isFNF = true;

                // Find the original multichannel M4A.
                var m4aFiles = Directory.GetFiles(folder, "*.m4a")
                    .Where(f => !Path.GetFileName(f).Equals(
                        "preview.m4a",
                        StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                var m4a = m4aFiles.FirstOrDefault(f =>
                    Path.GetFileNameWithoutExtension(f).Equals(
                        song.ShortName,
                        StringComparison.OrdinalIgnoreCase))
                    ?? m4aFiles.FirstOrDefault();

                // Respect an explicitly supplied M4A file.
                if (File.Exists(input) &&
                    Path.GetExtension(input).Equals(
                        ".m4a", StringComparison.OrdinalIgnoreCase))
                {
                    if (Path.GetFileName(input).Equals(
                        "preview.m4a",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidDataException(
                            "Please select the full song, not its preview.");
                    }

                    m4a = input;
                }

                if (!string.IsNullOrEmpty(m4a))
                {
                    var output = Path.Combine(
                        GetSongWorkFolder(), "audio.fogg");

                    var timer = Stopwatch.StartNew();

                    var result = await Task.Run(() => FortniteOpusRemuxer.Convert(m4a, output)).ConfigureAwait(true);

                    Debug.WriteLine(
                        "Fortnite audio remux: " +
                        timer.ElapsedMilliseconds + " ms");

                    if (result.Channels != 10 ||
                        !ConfigureFortniteAudio(output))
                    {
                        throw new InvalidDataException(
                            "Invalid Fortnite multichannel audio.");
                    }
                }
                else
                {
                    var files = FindLooseAudioFiles(folder);

                    if (files.Length == 0)
                    {
                        throw new FileNotFoundException(
                            "No supported Fortnite audio found.");
                    }

                    var combined = files.FirstOrDefault(f =>
                        Path.GetFileNameWithoutExtension(f).Equals(
                            song.ShortName,
                            StringComparison.OrdinalIgnoreCase));

                    combined = combined ?? files.FirstOrDefault(f =>
                        Path.GetFileNameWithoutExtension(f).Equals(
                            "song", StringComparison.OrdinalIgnoreCase));

                    combined = combined ??
                        (files.Length == 1 ? files[0] : null);

                    if (combined == null ||
                        !ConfigureFortniteAudio(combined))
                    {
                        ConfigureLooseAudioFiles(files);
                    }
                }

                if (song.PreviewStart == 0)
                {
                    song.PreviewStart = 30000;
                }

                loadDTA();

                // Album artwork.
                var png = Path.Combine(folder, "album.png");
                var jpg = Path.Combine(folder, "album.jpg");
                var defaultArt = Path.Combine(
                    Application.StartupPath, "res", "fnf.png");

                if (File.Exists(png))
                {
                    getImage(png);
                }
                else if (File.Exists(jpg))
                {
                    getImage(jpg);
                }
                else if (File.Exists(defaultArt))
                {
                    getImage(defaultArt);
                }

                // Read synchronized lyrics.
                var midi = Path.Combine(folder, "notes.mid");

                if (!File.Exists(midi) &&
                    !string.IsNullOrEmpty(song.ShortName))
                {
                    midi = Path.Combine(
                        folder, song.ShortName + ".mid");
                }

                if (File.Exists(midi))
                {
                    try
                    {
                        MIDITools.Initialize(true);

                        if (MIDITools.ReadMIDIFile(midi, 170, true))
                        {
                            song.BPM = MIDITools.MIDIInfo.AverageBPM;

                            lblLyrics.Visible =
                                MIDITools.LyricsVocals.Lyrics.Any() &&
                                MIDITools.PhrasesVocals.Phrases.Any();
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(
                            "Fortnite MIDI error: " + ex);

                        lblLyrics.Visible = false;
                    }
                }

                PrepareSongVideo(folder);
                Height = maxHeight;
                picPlayPause.Cursor = Cursors.Hand;
                picStop.Cursor = Cursors.Hand;

                await StartPlayback().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error loading Fortnite Festival song:\n\n" +
                    ex.Message,
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                StopPlayback();
            }
            finally
            {
                picWorking.Visible = false;
            }
        }

        private async Task ExtractPowerGig(string file)
        {
            await loadDefaults().ConfigureAwait(true);

            var onyx_dir = Path.Combine(
                Application.StartupPath, "bin", "onyx");

            var onyx = Path.Combine(onyx_dir, "onyx.exe");

            if (!File.Exists(onyx))
            {
                Directory.CreateDirectory(onyx_dir);

                var result = MessageBox.Show(
                    "Playing encrypted Power Gig DLC requires Onyx CLI.\n\n" +
                    "Due to its size, Onyx is not included with Nautilus.\n\n" +
                    "Download the Windows onyx-command-line ZIP and extract " +
                    "its contents into:\n\n" +
                    onyx_dir + "\n\n" +
                    "Make sure onyx.exe is directly inside that folder, " +
                    "then load your Power Gig file again.\n\n" +
                    "Would you like to open the Onyx download page?",
                    Text,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information);

                if (result == DialogResult.Yes)
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "https://github.com/mtolly/onyx/releases/latest",
                        UseShellExecute = true
                    });
                }

                return;
            }

            var extracted_path =
                CreateSongWorkSubfolder("powergig_extracted") + "\\";
            var package = new STFSPackage(file);
            if (!package.ExtractPayload(extracted_path, true, false))
            {
                MessageBox.Show("Failed to extract file contents, can't play this song", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                package.CloseIO();
                return;
            }
            package.CloseIO();

            var root_folder = extracted_path + "Root";
            var data_file = root_folder + "\\Data.hdr.e.2";

            var XML = Tools.ExtractWithOnyx(data_file, root_folder);
            if (string.IsNullOrEmpty(XML))
            {
                MessageBox.Show("Failed to extract and decrypt the contents, can't play this song", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }
                        
            //resulting XML file is compressed, need to decompress it
            if (!Tools.DecompressXML(XML))
            {
                MessageBox.Show("Failed to decompress the XML file, can't play this song", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }

            await ExtractXMA(XML, false).ConfigureAwait(true);
        }

        private async Task ExtractXMA(
    string xml, bool resetSong = true)
        {
            if (resetSong)
            {
                await loadDefaults().ConfigureAwait(true);
            }

            picWorking.Visible = true;

            try
            {
                if (string.IsNullOrWhiteSpace(xml) ||
                    !File.Exists(xml))
                {
                    throw new FileNotFoundException(
                        "Power Gig XML not found.");
                }

                xml = Path.GetFullPath(xml);

                if (!Parser.ReadXMLFile(xml) ||
                    Parser.Songs == null ||
                    !Parser.Songs.Any())
                {
                    throw new InvalidDataException(
                        "Unable to read Power Gig metadata.");
                }

                var song = Parser.Songs[0];

                powerGigAudioPath = GetPowerGigAudioPath(xml);

                if (!File.Exists(powerGigAudioPath))
                {
                    throw new FileNotFoundException(
                        "Power Gig XMA audio not found.");
                }

                song.FilePath = powerGigAudioPath;

                // Validate native XMA decoding.
                InitBass();

                var stream = BASS_VGMSTREAM_StreamCreate(
                    powerGigAudioPath,
                    BASSFlag.BASS_STREAM_DECODE |
                    BASSFlag.BASS_SAMPLE_FLOAT);

                if (stream == 0)
                {
                    throw new InvalidDataException(
                        "Unable to open Power Gig audio: " +
                        Bass.BASS_ErrorGetCode());
                }

                try
                {
                    var info = Bass.BASS_ChannelGetInfo(stream);

                    if (info != null)
                    {
                        song.ChannelsTotal = info.chans;
                    }

                    var bytes = Bass.BASS_ChannelGetLength(stream);

                    if (bytes > 0)
                    {
                        song.Length = (int)Math.Round(
                            Bass.BASS_ChannelBytes2Seconds(
                                stream, bytes) * 1000.0);
                    }
                }
                finally
                {
                    Bass.BASS_StreamFree(stream);
                }

                var folder = Path.GetDirectoryName(xml);

                var workspace =
                    CreateSongWorkSubfolder("powergig_prepared");

                // Optional MIDI conversion.
                var sourceMidi = Path.ChangeExtension(xml, ".mid");
                var outputMidi = Path.Combine(workspace, "notes.mid");

                try
                {
                    if (File.Exists(sourceMidi))
                    {
                        var inputMidi = Path.Combine(
                            workspace, "source.mid");

                        File.Copy(sourceMidi, inputMidi, true);

                        var converted = await Task.Run(() =>
                            PowerGigConverter.ConvertPowerGigMidi(
                                inputMidi, outputMidi, xml))
                            .ConfigureAwait(true);

                        if (!converted)
                        {
                            Tools.DeleteFile(outputMidi);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(
                        "Power Gig MIDI: " + ex.Message);

                    Tools.DeleteFile(outputMidi);
                }

                ReadOptionalGameLyrics(song, outputMidi);

                loadDTA();

                // Artwork
                var art = new[]
                {
            Path.Combine(folder, "album.png"),
            Path.Combine(folder, "album.jpg"),
            Path.Combine(folder, "album.jpeg")
        }.FirstOrDefault(File.Exists);

                if (!string.IsNullOrEmpty(art))
                {
                    getImage(art);
                }
                else
                {
                    await DownloadAlbumArt(new ArtworkRequest
                    {
                        Album = song.Album,
                        TrackTitle = song.Name,
                        Artist = song.Artist,
                        ReleaseYear = song.YearReleased
                    }).ConfigureAwait(true);
                }

                Height = maxHeight;
                picPlayPause.Cursor = Cursors.Hand;
                picStop.Cursor = Cursors.Hand;

                if (picAutoPlay.Tag.ToString() == "autoplay" ||
                    exportPowerGigAudio.Checked)
                {
                    await StartPlayback().ConfigureAwait(true);
                }
            }
            catch
            {
                StopPlayback();
                ClearSongWorkFolder();

                powerGigAudioPath = null;

                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;

                throw;
            }
            finally
            {
                picWorking.Visible = false;
            }
        }

        private async Task DownloadAlbumArt(ArtworkRequest request)
        {
            try
            {
                var folder = CreateSongWorkSubfolder(
                    "download_" + Guid.NewGuid().ToString("N"));

                var outputPath = Path.Combine(folder, "album.png");

                if (!await ItunesArtworkDownloader
                    .DownloadSongArtAsync(request, outputPath)
                    .ConfigureAwait(true))
                {
                    return;
                }

                if (!File.Exists(outputPath))
                    return;

                using (var artwork = Tools.NemoLoadImage(outputPath))
                {
                    SetAlbumArtwork(artwork);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Album artwork download failed: " + ex.Message);
            }
        }

        private async Task PlayGHWTDEFolder(string ini)
        {
            await loadDefaults().ConfigureAwait(true);

            picWorking.Visible = true;

            try
            {
                if (!Parser.ReadGHWTDEFile(ini) ||
                    Parser.Songs == null ||
                    !Parser.Songs.Any())
                {
                    throw new InvalidDataException(
                        "Unable to read GHWT:DE metadata.");
                }

                var song = Parser.Songs[0];
                var name = song.InternalName;

                if (string.IsNullOrWhiteSpace(name) ||
                    name == "." ||
                    name == ".." ||
                    name.IndexOfAny(
                        Path.GetInvalidFileNameChars()) >= 0)
                {
                    throw new InvalidDataException(
                        "Invalid GHWT:DE song checksum.");
                }

                isGHWTDE = true;
                song.Multitrack = true;

                if (song.PreviewStart == 0)
                {
                    song.PreviewStart = 30000;
                }

                var folder = Path.GetDirectoryName(ini);

                var content = Path.Combine(folder, "Content");
                var music = Path.Combine(content, "MUSIC");

                var workspace = CreateSongWorkSubfolder("ghwtde");

                var timer = Stopwatch.StartNew();

                // Prepare audio and MIDI without blocking the UI.
                var midi = await Task.Run(() =>
                {
                    ExtractFSBAudio(
                        LoadGHWTFSBAudio(
                            Path.Combine(music, name + "_1.fsb.xen")),
                        Path.Combine(workspace, "drums_1.mp3"),
                        Path.Combine(workspace, "drums_2.mp3"),
                        Path.Combine(workspace, "drums_3.mp3"),
                        Path.Combine(workspace, "drums_4.mp3"));

                    ExtractFSBAudio(
                        LoadGHWTFSBAudio(
                            Path.Combine(music, name + "_2.fsb.xen")),
                        Path.Combine(workspace, "guitar.mp3"),
                        Path.Combine(workspace, "bass.mp3"),
                        Path.Combine(workspace, "vocals.mp3"));

                    ExtractFSBAudio(
                        LoadGHWTFSBAudio(
                            Path.Combine(music, name + "_3.fsb.xen")),
                        Path.Combine(workspace, "song.mp3"),
                        Path.Combine(workspace, "crowd.mp3"));

                    return PrepareGHWTDEMidi(
                        folder, name, workspace);

                }).ConfigureAwait(true);

                Debug.WriteLine(
                    "GHWT:DE extraction and MIDI: " +
                    timer.ElapsedMilliseconds + " ms");

                // Validate audio streams and determine duration.
                InitBass();

                var validFiles = new List<string>();

                int length = 0;

                foreach (var audio in Directory.GetFiles(
                    workspace, "*.mp3"))
                {
                    var stream = Bass.BASS_StreamCreateFile(
                        audio, 0L, 0L,
                        BASSFlag.BASS_STREAM_DECODE |
                        BASSFlag.BASS_SAMPLE_FLOAT);

                    if (stream == 0)
                    {
                        Debug.WriteLine(
                            "Invalid GHWT:DE stem: " +
                            Path.GetFileName(audio));

                        Tools.DeleteFile(audio);
                        continue;
                    }

                    try
                    {
                        var bytes = Bass.BASS_ChannelGetLength(stream);

                        if (bytes > 0)
                        {
                            var seconds =
                                Bass.BASS_ChannelBytes2Seconds(
                                    stream, bytes);

                            length = Math.Max(
                                length, (int)(seconds * 1000));
                        }

                        validFiles.Add(audio);
                    }
                    finally
                    {
                        Bass.BASS_StreamFree(stream);
                    }
                }

                if (validFiles.Count == 0 || length <= 0)
                {
                    throw new InvalidDataException(
                        "Unable to prepare GHWT:DE audio.");
                }

                ConfigureLooseAudioFiles(validFiles.ToArray());

                song.Length = length;

                // Populate available stems before displaying metadata.
                song.ChannelsDrums = validFiles.Any(f =>
                    Path.GetFileName(f).StartsWith(
                        "drums_", StringComparison.OrdinalIgnoreCase))
                    ? 2 : 0;

                song.ChannelsGuitar = File.Exists(
                    Path.Combine(workspace, "guitar.mp3")) ? 2 : 0;

                song.ChannelsBass = File.Exists(
                    Path.Combine(workspace, "bass.mp3")) ? 2 : 0;

                song.ChannelsVocals = File.Exists(
                    Path.Combine(workspace, "vocals.mp3")) ? 2 : 0;

                song.ChannelsCrowd = File.Exists(
                    Path.Combine(workspace, "crowd.mp3")) ? 2 : 0;

                loadDTA();

                // Album artwork.
                var art = new[]
                {
            Path.Combine(content, "album.png"),
            Path.Combine(content, "album.jpg"),
            Path.Combine(content, "album.jpeg"),
            Path.Combine(Application.StartupPath,
                "res", "ghwtde.png")
        }.FirstOrDefault(File.Exists);

                if (!string.IsNullOrEmpty(art))
                {
                    getImage(art);
                }

                // Read vocal lyrics without Rock Band difficulty checks.
                if (HasMidiHeader(midi))
                {
                    try
                    {
                        MIDITools.Initialize(true);

                        if (MIDITools.ReadMIDIFile(midi, 170, true))
                        {
                            song.BPM = MIDITools.MIDIInfo.AverageBPM;

                            lblLyrics.Visible =
                                MIDITools.LyricsVocals.Lyrics.Any() &&
                                MIDITools.PhrasesVocals.Phrases.Any();
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(
                            "GHWT:DE lyrics: " + ex.Message);

                        MIDITools.Initialize(true);
                        lblLyrics.Visible = false;
                    }
                }

                Height = maxHeight;
                picPlayPause.Cursor = Cursors.Hand;
                picStop.Cursor = Cursors.Hand;

                if (picAutoPlay.Tag.ToString() == "autoplay" ||
                    exportGHWTDEAudio.Checked)
                {
                    await StartPlayback().ConfigureAwait(true);
                }
            }
            catch
            {
                StopPlayback();
                ClearSongWorkFolder();

                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;

                throw;
            }
            finally
            {
                picWorking.Visible = false;
            }
        }

        private static byte[] LoadGHWTFSBAudio(string file)
        {
            if (!File.Exists(file))
            {
                throw new FileNotFoundException(
                    "FSB file not found.", file);
            }

            var data = File.ReadAllBytes(file);

            bool IsFSB4(byte[] bytes)
            {
                return bytes != null &&
                       bytes.Length > 0x80 &&
                       bytes[0] == 'F' &&
                       bytes[1] == 'S' &&
                       bytes[2] == 'B' &&
                       bytes[3] == '4';
            }

            if (!IsFSB4(data))
            {
                data = NemoTools.DecryptFile(data, file);
            }

            if (!IsFSB4(data))
            {
                throw new InvalidDataException(
                    "Unable to load or decrypt " +
                    Path.GetFileName(file));
            }

            return data;
        }

        private static void ExtractFSBAudio(
    byte[] fsbData, params string[] outputFiles)
        {
            const int frame = 384;
            const int offset = 0x80;

            var streams = new FileStream[outputFiles.Length];

            try
            {
                for (int i = 0; i < outputFiles.Length; i++)
                {
                    streams[i] = new FileStream(
                        outputFiles[i],
                        FileMode.Create,
                        FileAccess.Write,
                        FileShare.None,
                        65536);
                }

                int position = offset;

                while (position < fsbData.Length)
                {
                    for (int i = 0; i < streams.Length; i++)
                    {
                        if (position >= fsbData.Length)
                            break;

                        int count = Math.Min(
                            frame, fsbData.Length - position);

                        streams[i].Write(
                            fsbData, position, count);

                        position += count;
                    }
                }
            }
            finally
            {
                foreach (var stream in streams)
                {
                    stream?.Dispose();
                }
            }
        }

        private string PrepareGHWTDEMidi(
    string folder, string name, string workspace)
        {
            try
            {
                var existingMidi = Path.Combine(
                    folder, "notes.mid");

                if (HasMidiHeader(existingMidi))
                {
                    return existingMidi;
                }

                var expectedName = name + "_song.pak.xen";

                var packages = Directory.GetFiles(
                    folder, "*.pak.xen",
                    SearchOption.AllDirectories);

                var pak = packages.FirstOrDefault(p =>
                    Path.GetFileName(p).Equals(
                        expectedName,
                        StringComparison.OrdinalIgnoreCase))

                    ?? packages.FirstOrDefault(p =>
                        Path.GetFileName(p).Equals(
                            "a" + expectedName,
                            StringComparison.OrdinalIgnoreCase));

                if (string.IsNullOrEmpty(pak))
                {
                    return null;
                }

                var localPak = Path.Combine(
                    workspace, expectedName);

                var midi = Path.Combine(
                    workspace, "notes.mid");

                File.Copy(pak, localPak, true);

                var tools = new NemoTools();

                if (tools.ConvertGHWTDEMidi(localPak, midi) &&
                    HasMidiHeader(midi))
                {
                    return midi;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "GHWT:DE MIDI conversion: " + ex.Message);
            }

            return null;
        }

        private string songWorkFolder;

        private string GetSongWorkFolder()
        {
            if (string.IsNullOrEmpty(songWorkFolder))
            {
                songWorkFolder = Path.Combine(
                    Application.StartupPath,
                    "visualizer",
                    "work",
                    Guid.NewGuid().ToString("N"));
            }

            Directory.CreateDirectory(songWorkFolder);
            return songWorkFolder;
        }

        private string CreateSongWorkSubfolder(string name)
        {
            var folder = Path.Combine(GetSongWorkFolder(), name);
            Directory.CreateDirectory(folder);
            return folder;
        }

        private void ClearSongWorkFolder()
        {
            if (string.IsNullOrEmpty(songWorkFolder))
                return;

            var root = Path.GetFullPath(Path.Combine(
                Application.StartupPath, "visualizer", "work"));

            var folder = Path.GetFullPath(songWorkFolder);

            songWorkFolder = null;

            if (!string.Equals(
                Path.GetDirectoryName(folder),
                root,
                StringComparison.OrdinalIgnoreCase) ||
                !Guid.TryParseExact(
                    Path.GetFileName(folder), "N", out _))
            {
                Debug.WriteLine(
                    "Refusing to delete unexpected workspace: " + folder);

                return;
            }

            Tools.DeleteFolder(folder, true);

            if (Directory.Exists(folder))
            {
                Debug.WriteLine(
                    "Unable to fully remove workspace: " + folder);
            }
        }

        private async Task loadCON(string con, STFSPackage package)
        {
            try
            {
                byte[] moggData;
                string midi = null;
                string albumart = null;

                try
                {
                    await loadDefaults().ConfigureAwait(true);

                    picWorking.Visible = true;
                    sCON = con;

                    var parser = new DTAParser();

                    var dta = package.GetFile("songs/songs.dta");

                    if (dta == null)
                    {
                        throw new InvalidDataException(
                            "Unable to locate songs.dta.");
                    }

                    parser.DTA = dta.Extract();

                    if (parser.DTA == null ||
                        !parser.ReadDTA(parser.DTA) ||
                        !parser.Songs.Any())
                    {
                        throw new InvalidDataException(
                            "Unable to read song metadata.");
                    }

                    if (parser.Songs.Count != 1)
                    {
                        throw new InvalidDataException(
                            "Please select a single song, not a pack.");
                    }

                    Parser = parser;

                    var song = Parser.Songs[0];

                    // Preserve Beatles and Green Day DLC detection.
                    var description = string.Join(" ", new[]
                    {
                        package.Header.Description,
                        package.Header.Title_Display,
                        package.Header.Title_Package
                    }).ToLowerInvariant();

                    isTBRBDLC =
                        package.Header.TitleID == 0x454108B1 ||
                        package.Header.TitleID == (uint)4294838225 ||
                        description.Contains("beatles") ||
                        description.Contains("tbrb") ||
                        string.Equals(song.Source, "beatles",
                            StringComparison.OrdinalIgnoreCase);

                    isGDRBDLC =
                        package.Header.TitleID == 0x454108E7;

                    var name = song.InternalName;
                    var songFolder = "songs/" + name + "/";
                    var songPath = songFolder + name;

                    var tempFolder = CreateSongWorkSubfolder("con");

                    // Audio
                    var mogg = package.GetFile(songPath + ".mogg");

                    if (mogg == null)
                    {
                        throw new FileNotFoundException(
                            "Unable to locate the song's MOGG.");
                    }

                    moggData = mogg.Extract();

                    if (moggData == null || moggData.Length == 0)
                    {
                        throw new InvalidDataException(
                            "Unable to extract the song's audio.");
                    }

                    // MIDI
                    try
                    {
                        var midiFile = package.GetFile(songPath + ".mid");

                        if (midiFile != null)
                        {
                            var output = Path.Combine(
                                tempFolder, "notes.mid");

                            if (midiFile.ExtractToFile(output) &&
                                HasMidiHeader(output))
                            {
                                midi = output;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("CON MIDI: " + ex.Message);
                    }

                    // Artwork
                    try
                    {
                        var artFile = package.GetFile(
                            songFolder + "gen/" + name + "_keep.png_xbox");

                        if (artFile != null)
                        {
                            var output = Path.Combine(
                                tempFolder, "album.png_xbox");

                            if (artFile.ExtractToFile(output))
                            {
                                albumart = output;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("CON artwork: " + ex.Message);
                    }
                }
                finally
                {
                    package.CloseIO();
                }

                loadDTA();

                if (!string.IsNullOrEmpty(albumart))
                {
                    getImage(albumart);
                }

                ReadOptionalRockBandMidi(midi);

                // Decode immediately, without blocking the UI thread.
                nautilus3.ReleaseStreamHandle();

                var success = await Task.Run(() =>
                    nautilus3.DecM(
                        moggData, false, false, DecryptMode.ToMemory))
                    .ConfigureAwait(true);

                if (!success ||
                    nautilus3.PlayingSongOggData == null ||
                    nautilus3.PlayingSongOggData.Length == 0)
                {
                    throw new InvalidDataException(
                        "Unable to process the song's audio.");
                }

                Height = maxHeight;

                await ProcessAudio().ConfigureAwait(true);
            }
            catch
            {
                StopPlayback();

                nautilus3.PlayingSongOggData = null;

                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;

                ClearSongWorkFolder();

                throw;
            }
            finally
            {
                picWorking.Visible = false;
            }
        }

        private void doShowAuthor()
        {
            lblBottom.Cursor = Cursors.Default;
            lblTop.Text = "Author:";
            if (!string.IsNullOrWhiteSpace(origAuthor))
            {
                lblBottom.Text = RemoveCloneHeroColor(origAuthor);
                lblBottom.ForeColor = GetCloneHeroColor(origAuthor);
            }
            else if (!string.IsNullOrWhiteSpace(author))
            {
                lblBottom.Text = RemoveCloneHeroColor(author);
                if (!string.IsNullOrEmpty(lblBottom.Text) && !lblBottom.Text.Contains(","))
                {
                    lblBottom.Cursor = Cursors.Hand;
                    toolTip1.SetToolTip(lblBottom, $"Click here to search for more {lblBottom.Text} songs");
                }
                lblBottom.ForeColor = GetCloneHeroColor(author);
            }
            else if (Parser.Songs[0].Source.Equals("beatles"))
            {
                lblBottom.Text = "Harmonix"; //all TBRB game songs are attributable to Harmonix
            }
            else
            {
                lblBottom.Text = "Unknown";
            }
        }
        
        private string RemoveCloneHeroColor(string author)
        {
            try
            {
                int startIndex = author.IndexOf('>') + 1;
                int endIndex = author.LastIndexOf('<');
                return author.Substring(startIndex, endIndex - startIndex);
            }
            catch
            {
                try
                {
                    int startIndex = author.IndexOf('<');
                    int endIndex = author.LastIndexOf('>') + 1;
                    var color = author.Substring(startIndex, endIndex - startIndex);
                    return author.Replace(color, "").Trim();
                }
                catch
                {
                    return author;
                }
            }            
        }

        private Color GetCloneHeroColor(string author)
        {
            try
            {
                int colorStartIndex = author.IndexOf('=') + 1;
                int colorEndIndex = author.IndexOf('>');
                string colorValue = author.Substring(colorStartIndex, colorEndIndex - colorStartIndex);

                Color color;
                try
                {
                    color = ColorTranslator.FromHtml(colorValue); // Convert from hex
                }
                catch
                {
                    color = Color.Black; // Default to black if invalid
                }

                return color;
            }
            catch
            {
                return Color.Black;
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (IsSongLoadInProgress || _videoClosing)
                return;

            //reset links in case this is a re-upload
            lblTop.Text = radioImgur.Checked ? "Uploading..." : "Saving...";
            lblBottom.Text = "";
            imgLink = "";
            if (RESOURCE_AUTHOR_LOGO == null)
            {
                picLogo.BorderStyle = BorderStyle.None;
            }
            picLastFM.Visible = false;
            
            //capture image
            using (bitmap = new Bitmap(picVisualizer.Width, picVisualizer.Height))
            {
                string xOut;
                               
                //NEW METHOD - seems to scale well
                picVisualizer.DrawToBitmap(bitmap, picVisualizer.ClientRectangle);

                picLastFM.Visible = true;//restore after grabbing screenshot

                if (radioLocal.Checked)
                {
                    //prepare to prompt user for save location and extension
                    var fileOutput = new SaveFileDialog
                        {
                            Filter = "JPG Image|*.jpg|PNG Image|*.png|Bitmap Image|*.bmp",
                            Title = "Where should I save the visual to?",
                            FileName = "visual_",
                        InitialDirectory = Directory.Exists(Tools.CurrentFolder)
                            ? Tools.CurrentFolder
                            : Environment.GetFolderPath(
                                Environment.SpecialFolder.MyPictures)
                    };
                    //if sCon has a value, i.e. we're working with a con
                    //prepopulate the fields for the user
                    if (!string.IsNullOrWhiteSpace(sCON))
                    {
                        fileOutput.InitialDirectory = Path.GetDirectoryName(sCON);
                        fileOutput.FileName = Path.GetFileNameWithoutExtension(sCON) + "_visual";
                    }
                    //show dialog, get final file name and extension
                    if (fileOutput.ShowDialog() == DialogResult.OK)
                    {
                        xOut = fileOutput.FileName;
                        Tools.CurrentFolder = Path.GetDirectoryName(xOut);
                    }
                    else
                    {
                        xOut = null;
                    }
                    if (xOut == null)
                    {
                        //re-enable the outlines for the Icon Slots
                        picIcon1.BorderStyle = BorderStyle.FixedSingle;
                        picIcon2.BorderStyle = BorderStyle.FixedSingle;
                        doShowAuthor();
                        return;
                    }
                }
                else
                {
                    xOut = Path.Combine(CreateSongWorkSubfolder("upload"), "visual.jpg");
                }
                ImageOut = xOut;
                //this is so image quality is higher than the default
                var myEncoder = Encoder.Quality;
                var myEncoderParameters = new EncoderParameters(1);
                var myEncoderParameter = new EncoderParameter(myEncoder, 100L);
                myEncoderParameters.Param[0] = myEncoderParameter;
                //set encoder based on user choice
                var imgFormat = Path.GetExtension(xOut);
                ImageCodecInfo myImageCodecInfo;
                switch (imgFormat)
                {
                    case "bmp":
                        myImageCodecInfo = Tools.GetEncoderInfo("image/bmp");
                        break;
                    case "png":
                        myImageCodecInfo = Tools.GetEncoderInfo("image/png");
                        break;
                    default:
                        myImageCodecInfo = Tools.GetEncoderInfo("image/jpeg");
                        break;
                }
                //save image
                bitmap.Save(xOut, myImageCodecInfo, myEncoderParameters);
                if (RESOURCE_AUTHOR_LOGO == null)
                {
                    picLogo.BorderStyle = BorderStyle.Fixed3D;
                }
                if (!radioImgur.Checked)
                {
                    if (File.Exists(ImageOut))
                    {
                        lblTop.Text = "Saved successfully";
                        lblBottom.Text = "Click to view";
                        toolTip1.SetToolTip(lblBottom, "Click here to view your saved image");
                        lblBottom.Cursor = Cursors.Hand;
                        imgLink = ImageOut;
                    }
                    else
                    {
                        lblTop.Text = "Saving failed!";
                    }
                    return;
                }
                picWorking.Visible = true;
                uploader.RunWorkerAsync();
            }
        }

        private async void Visualizer_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                if (IsSongLoadInProgress)
                {
                    e.Cancel = true;

                    MessageBox.Show(
                        "Please wait until the current song finishes loading.",
                        Text,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    return;
                }
                if (!_videoCloseReady && !picWorking.Visible)
                {
                    e.Cancel = true;

                    if (_videoClosing)
                        return;

                    _videoClosing = true;
                    Enabled = false;

                    StopPlayback();

                    await ClearSongVideoAsync().ConfigureAwait(true);

                    videoView.MediaPlayer = null;
                    _mediaPlayer.Dispose();
                    _libVLC.Dispose();

                    _videoCloseReady = true;

                    BeginInvoke(new Action(Close));
                    return;
                }
                if (!picWorking.Visible)
                {
                    StopPlayback();
                    ClearAlbumArtwork();
                    ClearSongWorkFolder();
                    SaveConfig();
                   
                    if (isRunningShortcut)
                    {
                        Environment.Exit(0);
                    }
                    return;
                }
                MessageBox.Show("Please wait until the current process finishes", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                e.Cancel = true;
            }
            catch { }
        }
        
        private void txtSong_TextChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
            if (reset || loading) return;
            txtSong.Text = Tools.FixFeaturedArtist(txtSong.Text);
            if (string.IsNullOrWhiteSpace(txtSong.Text)) return;
            CheckSongName(txtSong);
            MeasureSong(txtSong);
            picVisualizer.Invalidate();
        }

        private void MeasureAlbum()
        {
            /*//create font variable for measuring string size
            var f = new Font(ActiveFont, 11, FontStyle.Bold);
            SizeF name = TextRenderer.MeasureText(txtAlbum.Text.Trim(), f);
            var maxSize = txtYear2.Text.Trim().Length > 0 ? 160 : 200;
            if (name.Width <= maxSize) return;
            if (string.IsNullOrWhiteSpace(txtAlbum.Text.Trim())) return;
            var maxLength = txtYear2.Text.Trim().Length > 0 ? 19 : 24;
            txtAlbum.Text = txtAlbum.Text.Trim().Substring(0, maxLength) + "...";
            txtAlbum.SelectionStart = txtAlbum.Text.Length;
            picVisualizer.Invalidate();
            */
            //disable this, let the user arrange the size or not
        }

        private void MeasureSong(Control tb)
        {
            var song = tb.Text;

            //create font variable for measuring string size
            var f = new Font(ActiveFont, 20, FontStyle.Bold);

            SizeF name = TextRenderer.MeasureText(song, f);

            //don't want it bigger than point 20
            float fSize;
            if (name.Width > 200) //preset size reserved for the song name
            {
                var factor = 205/name.Width; //size + 5, just because it works well
                fSize = (20*factor);
            }
            else
            {
                fSize = 20;
            }

            if ((Decimal) fSize < numFontName.Minimum)
            {
                fSize = (float) numFontName.Minimum;
            }
            if ((Decimal) fSize > numFontName.Maximum)
            {
                fSize = (float) numFontName.Maximum;
            }

            if (tb == txtSong1 || tb == txtSong2)
            {
                if (((Decimal) fSize > song1 && song1 > 0) || ((Decimal) fSize > song2 && song2 > 0))
                {
                    return;
                }
            }

            if (tb == txtSong1)
            {
                song1 = (Decimal) fSize;
            }
            else if (tb == txtSong2)
            {
                song2 = (Decimal) fSize;
            }
            numFontName.Value = (Decimal)fSize;
            picVisualizer.Invalidate();
            if (numFontName.Value >= 10 || !txtSong.Visible) return;
            SplitJoinSong_Click(null, null);
        }

        private void CheckSongName(TextBoxBase box)
        {
            if (loading) return;
            var message = "";
            var songName = box.Text;

            for (var i = 1; i < 14; i++)
            {
                switch (i)
                {
                    case 1:
                        message = "rhythm version";
                        break;
                    case 2:
                        message = "rhytm version";
                        break;
                    case 3:
                        message = "rythm version";
                        break;
                    case 4:
                        message = "rytm version";
                        break;
                    case 5:
                        message = "2x bass pedal";
                        break;
                    case 6:
                        message = "2x bass";
                        break;
                    case 7:
                        message = "2x pedal";
                        break;
                    case 8:
                        message = "rb3 version";
                        break;
                    case 9:
                        message = "rb3version";
                        break;
                    case 10:
                        message = "rhythm guitar version";
                        break;
                    case 11:
                        message = "rhytm guitar version";
                        break;
                    case 12:
                        message = "rythm guitar version";
                        break;
                    case 13:
                        message = "rytm guitar version";
                        break;
                }

                if (!box.Text.ToLowerInvariant().Contains(message)) continue;
                switch (i)
                {
                    case 13:
                    case 12:
                    case 11:
                    case 10:
                    case 4:
                    case 3:
                    case 2:
                    case 1:
                        if (!bRhythm)
                        {
                            sendIcon(picRKeys.Image);
                            bRhythm = true;
                        }
                        break;
                    case 7:
                    case 6:
                    case 5:
                        pic2x.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\2x.png");
                        break;
                    case 9:
                    case 8:
                        sendIcon(rb3Version);
                        break;
                    default:
                        return;
                }
                songName = songName.ToLowerInvariant().Replace(message, "");
                songName = songName.ToLowerInvariant().Replace("()", "").Trim();
                songName = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(songName);
                box.Text = songName;
                box.SelectionStart = box.Text.Length;
            }
            picVisualizer.Invalidate();
        }

        private void txtArtist_TextChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
            if (reset || loading) return;
            txtArtist2.Text = Tools.FixFeaturedArtist(txtArtist2.Text);
            if (txtArtist.Text != "")
            {
                MeasureArtist(txtArtist);
            }
            picVisualizer.Invalidate();
        }

        private void MeasureArtist(Control tb)
        {
            var artist = tb.Text;

            //create font variable for measuring string size
            var f = new Font(ActiveFont, 20, FontStyle.Bold);

            SizeF name = TextRenderer.MeasureText(artist, f);

            //don't want it bigger than point 20
            float fSize;
            if (name.Width > 230) //preset size reserved for the artist name
            {
                var factor = 230/name.Width; //size + 5, just because it works well
                fSize = (20*factor);
            }
            else
            {
                fSize = 20;
            }
            if ((Decimal) fSize < numFontArtist.Minimum)
            {
                fSize = (float) numFontArtist.Minimum;
            }
            if ((Decimal) fSize > numFontArtist.Maximum)
            {
                fSize = (float) numFontArtist.Maximum;
            }

            if (tb == txtArtist1 || tb == txtArtist2)
            {
                if (((Decimal) fSize > artist1 && artist1 > 0) || ((Decimal) fSize > artist2 && artist2 > 0))
                {
                    return;
                }
            }

            if (tb == txtArtist1)
            {
                artist1 = (Decimal) fSize;
            }
            else if (tb == txtArtist2)
            {
                artist2 = (Decimal) fSize;
            }
            numFontArtist.Value = (Decimal)fSize;
            picVisualizer.Invalidate();
            if (numFontArtist.Value >= 10 || !txtArtist.Visible) return;
            SplitJoinArtist_Click(null, null);
        }

        private void txtAlbum_TextChanged(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAlbum.Text))
            {
                genreY = albumY;
                picGenreDown.Visible = true;
                picGenreUp.Visible = true;
            }
            else
            {
                genreY = 130f;
                picGenreDown.Visible = false;
                picGenreUp.Visible = false;
            }
            picVisualizer.Invalidate();
            if (reset) return;
            MeasureAlbum();
        }
        
        private void txtYear_TextChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
            if (reset) return;
            MeasureAlbum();
        }
        
        private void updatePlaybackInstruments()
        {
            PlayDrums = Parser.Songs[0].ChannelsDrums > 0;
            PlayBass = Parser.Songs[0].ChannelsBass > 0;
            PlayGuitar = Parser.Songs[0].ChannelsGuitar > 0;
            PlayKeys = Parser.Songs[0].ChannelsKeys > 0;
            PlayVocals = Parser.Songs[0].ChannelsVocals > 0;
            PlayCrowd = Parser.Songs[0].ChannelsCrowd > 0;
            PlayBacking = true;// should be always present per specifications
            try
            {
                var folder = Application.StartupPath + "\\res\\play\\";
                picPlayDrums.Image = Tools.NemoLoadImage(folder + (PlayDrums ? "drums" : "nodrums") + ".png");
                picPlayDrums.Enabled = PlayDrums;
                picPlayBass.Image = Tools.NemoLoadImage(folder + (PlayBass ? "bass" : "nobass") + ".png");
                picPlayBass.Enabled = PlayBass;
                picPlayGuitar.Image = Tools.NemoLoadImage(folder + (PlayGuitar ? "guitar" : "noguitar") + ".png");
                picPlayGuitar.Enabled = PlayGuitar;
                picPlayKeys.Image = Tools.NemoLoadImage(
                folder + (isBandFuse
                    ? (PlayKeys ? "guitar" : "noguitar")
                    : (PlayKeys ? "keys" : "nokeys")) + ".png");

                            toolTip1.SetToolTip(
                                picPlayKeys,
                                isBandFuse ? "Guitar 2" : "Keys");
                picPlayKeys.Enabled = PlayKeys;
                picPlayVocals.Image = Tools.NemoLoadImage(folder + (PlayVocals ? "vocals" : "novocals") + ".png");
                picPlayVocals.Enabled = PlayVocals;
                picPlayCrowd.Image = Tools.NemoLoadImage(folder + (PlayCrowd ? "crowd" : "nocrowd") + ".png");
                picPlayCrowd.Enabled = PlayCrowd;
                picPlayBacking.Image = Tools.NemoLoadImage(folder + (PlayBacking ? "backing" : "nobacking") + ".png");
                picPlayBacking.Enabled = PlayBacking;
            }
            catch (Exception)
            {
                MessageBox.Show("There was an error loading the playback images, make sure you haven't deleted any files", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }

        public void loadDTA()
        {
            updatePlaybackInstruments();
            PlaybackSeconds = Parser.Songs[0].PreviewStart == 0 || picPreview.Tag.ToString() == "song" ? 0 : (double)Parser.Songs[0].PreviewStart / 1000;
            lblSongLength.Text = Parser.GetSongDuration(Parser.Songs[0].Length.ToString(CultureInfo.InvariantCulture));
            UpdateTime();            
            try
            {
                origAuthor = "";
                author = "";
                loading = true;
                txtSong.Text = string.IsNullOrWhiteSpace(Parser.Songs[0].OverrideName) ? Parser.Songs[0].Name : Parser.Songs[0].OverrideName;
                var artist = Parser.Songs[0].Artist.Trim();
                if (isTBRBDLC && string.IsNullOrEmpty(artist) || Parser.Songs[0].Source.Equals("beatles"))
                {
                    artist = "The Beatles";
                }
                else if (isGDRBDLC && string.IsNullOrEmpty(artist))
                {
                    artist = "Green Day";
                }
                txtArtist.Text = artist;
                songArtist = artist;
                songAlbum = Parser.Songs[0].Album;
                txtAlbum.Text = Parser.Songs[0].Album;
                txtTrack.Text = Parser.Songs[0].TrackNumber <= 0 ? "" : Parser.Songs[0].TrackNumber.ToString(CultureInfo.InvariantCulture);
                txtYear.Text = Parser.Songs[0].YearReleased == 0 ? "" : Parser.Songs[0].YearReleased.ToString(CultureInfo.InvariantCulture);
                txtYear2.Text = Parser.Songs[0].YearRecorded == 0 ? "" : Parser.Songs[0].YearRecorded.ToString(CultureInfo.InvariantCulture);
                var vocal_parts = Parser.Songs[0].VocalParts;
                txtTime.Text = Parser.Songs[0].Length == 0 ? "" : Parser.GetSongDuration(Parser.Songs[0].Length.ToString(CultureInfo.InvariantCulture));
                diffDrums.Tag = Parser.Songs[0].DrumsDiff;
                if (Parser.Songs[0].BassDiff > 0)
                {
                    diffBass.Tag = Parser.Songs[0].BassDiff;
                } 
                else if (Parser.Songs[0].RhythmBass || Parser.Songs[0].RhythmDiff > 0)
                {
                    diffBass.Tag =  Parser.Songs[0].RhythmDiff;
                }
                else
                {
                    diffBass.Tag = 0;
                }
                diffGuitar.Tag = Parser.Songs[0].GuitarDiff;
                diffVocals.Tag = Parser.Songs[0].VocalsDiff;
                diffKeys.Tag = Parser.Songs[0].KeysDiff;
                if (Parser.Songs[0].ProBassDiff > 0)
                {
                    diffBass.Tag = Parser.Songs[0].ProBassDiff;
                    proBass.Tag = 1;
                }
                else
                {
                    proBass.Tag = 0;
                }

                if (Parser.Songs[0].ProGuitarDiff > 0)
                {
                    diffGuitar.Tag = Parser.Songs[0].ProGuitarDiff;
                    proGuitar.Tag = 1;
                }
                else
                {
                    proGuitar.Tag = 0;
                }
                if (Parser.Songs[0].ProKeysDiff > 0)
                {
                    diffKeys.Tag = Parser.Songs[0].ProKeysDiff;
                    proKeys.Tag = 1;
                }
                else
                {
                    proKeys.Tag = 0;
                    ProKeysEnabled = false;
                }
                txtGenre.Text = Parser.Songs[0].Genre;
                txtSubGenre.Text = Parser.Songs[0].SubGenre == null ? "" : Parser.Songs[0].SubGenre;
                if (txtSubGenre.Text != txtGenre.Text && txtSubGenre.Text != "Other")
                {
                    chkSubGenre.Checked = true;
                }
                try
                {
                    cboRating.SelectedIndex = Parser.Songs[0].Rating - 1;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("There was an error:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                author = Parser.Songs[0].ChartAuthor == null ? "" : Parser.Songs[0].ChartAuthor.Replace("&", "&&"); //fix for Nunchuk & Sygenysis

                if (Parser.Songs[0].DisableProKeys)
                {
                    proKeys.Image = null;
                }
                if (Parser.Songs[0].RhythmBass)
                {
                    bRhythm = true;
                    sendIcon(picRBass.Image);
                }
                if (Parser.Songs[0].RhythmKeys && !bRhythm)
                {
                    bRhythm = true;
                    sendIcon(picRKeys.Image);
                }
                pic2x.Tag = Parser.Songs[0].DoubleBass ? 1 : 0;
                if (Parser.Songs[0].Karaoke)
                {
                    sendIcon(picKaraoke.Image);
                }
                if (Parser.Songs[0].Multitrack)
                {
                    sendIcon(picMulti.Image);
                }
                if (Parser.Songs[0].Convert)
                {
                    if (picIcon1.Image == null || picIcon2.Image == null)
                    {
                        sendIcon(picConvert1.Image);
                    }
                }
                if (Parser.Songs[0].DIYStems)
                {
                    sendIcon(picDIYStems.Image);
                }
                if (Parser.Songs[0].PartialMultitrack)
                {
                    sendIcon(picPartial.Image);
                }
                if (Parser.Songs[0].UnpitchedVocals)
                {
                    sendIcon(picUnpitched.Image);
                }
                if (Parser.Songs[0].RB3Version)
                {
                    sendIcon(rb3Version);
                }
                if (Parser.Songs[0].CATemh)
                {
                    if ((picIcon1.Image == null || picIcon2.Image == null) && !isXOnly)
                    {
                        sendIcon(catEMH);
                    }
                }
                if (Parser.Songs[0].ExpertOnly)
                {
                    if ((picIcon1.Image == null || picIcon2.Image == null) && !isXOnly)
                    {
                        sendIcon(expertOnly);
                    }
                    isXOnly = true;
                }
                loading = false;
                CheckSongName(txtSong);
                if (txtSong.Text != "")
                {
                    MeasureSong(txtSong);
                }
                MeasureArtist(txtArtist);
                switch (vocal_parts)
                {
                    case 2:
                        intVocals = 2;
                        break;
                    case 3:
                        intVocals = 3;
                        break;
                    default:
                        intVocals = 1;
                        break;
                }               
                if (string.IsNullOrWhiteSpace(txtAlbum.Text))
                {
                    genreY = albumY;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("There was a problem Visualizing that file\nError: " + ex.Message, "Visualizer",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            doShowAuthor();
            picVisualizer.Invalidate();
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            try
            {
                using (var dialog = new OpenFileDialog
                {
                    Title = "Open song file",
                    InitialDirectory = Tools.CurrentFolder
                })
                {
                    if (dialog.ShowDialog() != DialogResult.OK)
                        return;

                    await LoadInputAsync(dialog.FileName)
                        .ConfigureAwait(true);
                }
            }
            catch { }
        }

        private void helpToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var message = Tools.ReadHelpFile("vi");
            var help = new HelpForm(Text + " - Help", message);
            help.ShowDialog();
        }

        private void sendImage(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            clicks++;
            if (clicks == 2)
            {
                clicks = 0;
                if (pictureFrom == sender)
                {
                    sendIcon(((PictureBox)sender).Image);
                    return;
                }
            }
            pictureFrom = ((PictureBox)(sender));
            var image = pictureFrom == picIcon1 ? RESOURCE_ICON1 : (pictureFrom == picIcon2 ? RESOURCE_ICON2 : ((PictureBox)(sender)).Image);
            if (image == null) return;
            DoDragDrop(image, DragDropEffects.Move);
            picVisualizer.Invalidate();
        }

        private void picIcon1_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.Bitmap))
                e.Effect = DragDropEffects.Move;
        }

        private void picIcon2_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.Bitmap))
                e.Effect = DragDropEffects.Move;
        }

        private void receiveImage(object sender, DragEventArgs e)
        {
            try
            {
                var icon = (Bitmap) e.Data.GetData(DataFormats.Bitmap);
                if (pictureFrom == picIcon1)
                {
                    RESOURCE_ICON1 = RESOURCE_ICON2;
                }
                else if (pictureFrom == picIcon2)
                {
                    RESOURCE_ICON2 = RESOURCE_ICON1;
                }
                if (sender == picIcon1)
                {
                    RESOURCE_ICON1 = icon;
                }
                else
                {
                    RESOURCE_ICON2 = icon;
                }
                clicks = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("There was an error:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            picVisualizer.Invalidate();
        }

        private void sendIcon(Image icon)
        {
            var bmp = icon;
            if (bmp == null) return;
            if (RESOURCE_ICON1 == null)
            {
                RESOURCE_ICON1 = bmp;
            }
            else
            {
                if (RESOURCE_ICON2 != null)
                {
                    RESOURCE_ICON1 = RESOURCE_ICON2;
                }
                RESOURCE_ICON2 = bmp;
            }
            picVisualizer.Invalidate();
        }
        
        private void lblGenre_Click(object sender, EventArgs e)
        {
            chkGenre.Checked = !chkGenre.Checked;
        }

        private void lblSubGenre_Click(object sender, EventArgs e)
        {
            chkSubGenre.Checked = !chkSubGenre.Checked;
        }
        
        private void ChangeColor(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            colorDialog1.Color = ((PictureBox)(sender)).BackColor;
            colorDialog1.CustomColors = new[] { ColorTranslator.ToOle(DefaultColorDark), ColorTranslator.ToOle(DefaultColorLight) };
            colorDialog1.SolidColorOnly = true;
            colorDialog1.ShowDialog();
            ((PictureBox)(sender)).BackColor = colorDialog1.Color;
            switch (((PictureBox)(sender)).Name)
            {
                case "barSong":
                    songColor = colorDialog1.Color;
                    break;
                case "barArtist":
                    artistColor = colorDialog1.Color;
                    break;
                case "barTime":
                    timeColor = colorDialog1.Color;
                    break;
                case "barAlbum":
                    albumColor = colorDialog1.Color;
                    break;
                case "barYear":
                    yearColor = colorDialog1.Color;
                    break;
                case "barGenre":
                    genreColor = colorDialog1.Color;
                    break;
            }
            picVisualizer.Invalidate();
        }
        
        private void songJoystick_MouseMove(object sender, MouseEventArgs e)
        {
            if (songJoystick.Cursor != Cursors.NoMove2D) return;
            if (MousePosition.X != mouseX)
            {
                if (MousePosition.X > mouseX)
                {
                    songX = songX + (MousePosition.X - mouseX);
                }
                else if (MousePosition.X < mouseX)
                {
                    songX = songX - (mouseX - MousePosition.X);
                }
                mouseX = MousePosition.X;
            }
            picVisualizer.Invalidate();
            if (MousePosition.Y == mouseY) return;
            if (MousePosition.Y > mouseY)
            {
                songY = songY + (MousePosition.Y - mouseY);
            }
            else if (MousePosition.Y < mouseY)
            {
                songY = songY - (mouseY - MousePosition.Y);
            }
            mouseY = MousePosition.Y;
            picVisualizer.Invalidate();
        }
        
        private void artistJoystick_MouseMove(object sender, MouseEventArgs e)
        {
            if (artistJoystick.Cursor != Cursors.NoMove2D) return;
            if (MousePosition.X != mouseX)
            {
                if (MousePosition.X > mouseX)
                {
                    artistX = artistX + (MousePosition.X - mouseX);
                }
                else if (MousePosition.X < mouseX)
                {
                    artistX = artistX - (mouseX - MousePosition.X);
                }
                mouseX = MousePosition.X;
            }
            picVisualizer.Invalidate();
            if (MousePosition.Y == mouseY) return;
            if (MousePosition.Y > mouseY)
            {
                artistY = artistY + (MousePosition.Y - mouseY);
            }
            else if (MousePosition.Y < mouseY)
            {
                artistY = artistY - (mouseY - MousePosition.Y);
            }
            mouseY = MousePosition.Y;
            picVisualizer.Invalidate();
        }

        private void saveProfileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var sfd = new SaveFileDialog
                {
                    InitialDirectory = Tools.CurrentFolder,
                    Filter = "Visualizer Profile|*.vis",
                    Title = "Save Visualizer Profile",
                };
            sfd.ShowDialog();
            if (string.IsNullOrWhiteSpace(sfd.FileName)) return;
            UserProfile = sfd.FileName + ".vis";
            if (string.IsNullOrWhiteSpace(UserProfile)) return;
            try
            {
                if (File.Exists(UserProfile))
                {
                    if (MessageBox.Show("A profile with the name " + Path.GetFileName(sfd.FileName) + " already exists\nDo you want to overwrite it?", "File already exists!",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) != DialogResult.Yes)
                    {
                        saveProfileToolStripMenuItem.PerformClick();
                        return;
                    }
                }
                var sw = new StreamWriter(UserProfile, false, Encoding.Default);
                sw.WriteLine("//Visualizer Profile");
                sw.WriteLine("//DO NOT EDIT MANUALLY");
                sw.WriteLine("songColor=#" + songColor.R.ToString("X2") + songColor.G.ToString("X2") + songColor.B.ToString("X2"));
                sw.WriteLine("artistColor=#" + artistColor.R.ToString("X2") + artistColor.G.ToString("X2") + artistColor.B.ToString("X2"));
                sw.WriteLine("timeColor=#" + timeColor.R.ToString("X2") + timeColor.G.ToString("X2") + timeColor.B.ToString("X2"));
                sw.WriteLine("albumColor=#" + albumColor.R.ToString("X2") + albumColor.G.ToString("X2") + albumColor.B.ToString("X2"));
                sw.WriteLine("yearColor=#" + yearColor.R.ToString("X2") + yearColor.G.ToString("X2") + yearColor.B.ToString("X2"));
                sw.WriteLine("genreColor=#" + genreColor.R.ToString("X2") + genreColor.G.ToString("X2") + genreColor.B.ToString("X2"));
                sw.WriteLine("songFontSize=" + numFontName.Value);
                sw.WriteLine("artistFontSize=" + numFontArtist.Value);
                sw.WriteLine("timeFontSize=" + numFontTime.Value);
                sw.WriteLine("authorLogoX=" + picLogo.Left);
                sw.WriteLine("authorLogoY=" + picLogo.Top);
                sw.Dispose();
                Tools.CurrentFolder = Path.GetDirectoryName(UserProfile);
                MessageBox.Show("Visualizer Profile saved successfully!", "Success", MessageBoxButtons.OK,MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("There was an error saving your Visualizer Profile\nThe error I got was:\n\n" + ex.Message,"Error!", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void loadProfileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            UserProfile = "";
            try
            {
                var ofd = new OpenFileDialog
                    {
                        InitialDirectory = Tools.CurrentFolder,
                        Filter = "Visualizer Profile|*.vis",
                        Title = "Open Visualizer Profile"
                    };
                ofd.ShowDialog();
                if (string.IsNullOrWhiteSpace(ofd.FileName)) return;
                if (string.IsNullOrWhiteSpace(ofd.FileName)) return;
                UserProfile = ofd.FileName;
                loadProfile();
                Tools.CurrentFolder = Path.GetDirectoryName(UserProfile);
            }
            catch (Exception ex)
            {
                MessageBox.Show("There was an error loading the Visualizer Profile\nThe error I got was\n\n" + ex.Message, "Error!",MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void loadProfile()
        {
            if (!File.Exists(UserProfile)) return;
            var sr = new StreamReader(UserProfile, Encoding.Default);
            try
            {
                sr.ReadLine();//skip header
                sr.ReadLine();//skip header
                songColor = ColorTranslator.FromHtml(Tools.GetConfigString(sr.ReadLine()));
                artistColor = ColorTranslator.FromHtml(Tools.GetConfigString(sr.ReadLine()));
                timeColor = ColorTranslator.FromHtml(Tools.GetConfigString(sr.ReadLine()));
                albumColor = ColorTranslator.FromHtml(Tools.GetConfigString(sr.ReadLine()));
                yearColor = ColorTranslator.FromHtml(Tools.GetConfigString(sr.ReadLine()));
                genreColor = ColorTranslator.FromHtml(Tools.GetConfigString(sr.ReadLine()));
                numFontName.Value = Convert.ToDecimal(Tools.GetConfigString(sr.ReadLine()));
                numFontArtist.Value = Convert.ToDecimal(Tools.GetConfigString(sr.ReadLine()));
                numFontTime.Value = Convert.ToDecimal(Tools.GetConfigString(sr.ReadLine()));
                picLogo.Left = Convert.ToInt16(Tools.GetConfigString(sr.ReadLine()));
                picLogo.Top = Convert.ToInt16(Tools.GetConfigString(sr.ReadLine()));
            }
            catch (Exception)
            {}
            sr.Dispose();
            barSong.BackColor = songColor;
            barArtist.BackColor = artistColor;
            barTime.BackColor = timeColor;
            barYear.BackColor = yearColor;
            barAlbum.BackColor = albumColor;
            barGenre.BackColor = genreColor;
            picVisualizer.Invalidate();
        }

        private void txtSong1_TextChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
            if (reset || loading) return;
            txtSong1.Text = Tools.FixFeaturedArtist(txtSong1.Text);
            if (string.IsNullOrWhiteSpace(txtSong1.Text))
            {
                txtSong2.Text = "";
                txtSong2.Enabled = false;
            }
            else
            {
                txtSong2.Enabled = true;
            }
            if (txtSong1.Text.Length > txtSong2.Text.Length)
            {
                if (string.IsNullOrWhiteSpace(txtSong1.Text)) return;
                CheckSongName(txtSong1);
                MeasureSong(txtSong1);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(txtSong2.Text)) return;
                CheckSongName(txtSong2);
                MeasureSong(txtSong2);
            }
            picVisualizer.Invalidate();
        }

        private void txtSong2_TextChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
            if (reset || loading) return;
            txtSong2.Text = Tools.FixFeaturedArtist(txtSong2.Text);
            if (txtSong2.Text.Length > txtSong1.Text.Length)
            {
                if (string.IsNullOrWhiteSpace(txtSong2.Text)) return;
                CheckSongName(txtSong2);
                MeasureSong(txtSong2);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(txtSong1.Text)) return;
                CheckSongName(txtSong1);
                MeasureSong(txtSong1);
            }
            picVisualizer.Invalidate();
        }

        private void txtArtist1_TextChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
            if (reset || loading) return;
            txtArtist1.Text = Tools.FixFeaturedArtist(txtArtist1.Text);
            if (string.IsNullOrWhiteSpace(txtArtist1.Text))
            {
                txtArtist2.Text = "";
                txtArtist2.Enabled = false;
            }
            else
            {
                txtArtist2.Enabled = true;
            }
            if (txtArtist1.Text.Length > txtArtist2.Text.Length && !string.IsNullOrWhiteSpace(txtArtist1.Text))
            {
                MeasureArtist(txtArtist1);
            }
            else if (!string.IsNullOrWhiteSpace(txtArtist2.Text))
            {
                MeasureArtist(txtArtist2);
            }
            picVisualizer.Invalidate();
        }

        private void txtArtist2_TextChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
            if (reset || loading) return;
            txtArtist2.Text = Tools.FixFeaturedArtist(txtArtist2.Text);
            if (txtArtist2.Text.Length > txtArtist1.Text.Length && !string.IsNullOrWhiteSpace(txtArtist2.Text))
            {
                MeasureArtist(txtArtist2);
            }
            else if (!string.IsNullOrWhiteSpace(txtArtist1.Text))
            {
                MeasureArtist(txtArtist1);
            }
            picVisualizer.Invalidate();
        }

        private void SplitJoinSong_Click(object sender, EventArgs e)
        {
            if (SplitJoinSong.Text == "SPLIT")
            {
                if (string.IsNullOrWhiteSpace(txtSong.Text)) return;
                int divider;
                if (txtSong.Text.Contains("("))
                {
                    divider = txtSong.Text.IndexOf("(", StringComparison.Ordinal) - 1;
                }
                else if (txtSong.Text.Contains("feat"))
                {
                    divider = txtSong.Text.IndexOf("feat", StringComparison.Ordinal) - 1;
                }
                else if (txtSong.Text.Contains("ft."))
                {
                    divider = txtSong.Text.IndexOf("ft.", StringComparison.Ordinal) - 1;
                }
                else
                {
                    divider = txtSong.Text.Length/2;
                    divider = txtSong.Text.IndexOf(" ", divider, StringComparison.Ordinal);
                }
                if (divider <= 0)
                {
                    divider = txtSong.Text.IndexOf(" ", StringComparison.Ordinal);
                }
                if (divider <= 0)
                {
                    MessageBox.Show("What do you want me to split?\nI can't find a space in the song name!",
                                    Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    return;
                }
                txtSong1.Visible = true;
                txtSong2.Visible = true;
                txtSong.Visible = false;
                txtSong1.Text = txtSong.Text.Substring(0, divider).Trim();
                txtSong2.Text = txtSong.Text.Substring(divider + 1, txtSong.Text.Length - divider - 1).Trim();
                txtSong.Text = "";
                txtSong2.Focus();
                txtSong2.SelectionStart = txtSong2.Text.Length;
                SplitJoinSong.Text = "JOIN";
            }
            else
            {
                txtSong1.Visible = false;
                txtSong2.Visible = false;
                txtSong.Visible = true;
                txtSong.Text = txtSong1.Text.Trim() + " " + txtSong2.Text.Trim();
                txtSong1.Text = "";
                txtSong2.Text = "";
                song1 = 0;
                song2 = 0;
                txtSong.Focus();
                txtSong.SelectionStart = txtSong.Text.Length;
                SplitJoinSong.Text = "SPLIT";
            }
            picVisualizer.Invalidate();
        }

        private void SplitJoinArtist_Click(object sender, EventArgs e)
        {
            if (SplitJoinArtist.Text == "SPLIT")
            {
                if (string.IsNullOrWhiteSpace(txtArtist.Text)) return;
                int divider;
                if (txtArtist.Text.Contains("("))
                {
                    divider = txtArtist.Text.IndexOf("(", StringComparison.Ordinal) - 1;
                }
                else if (txtArtist.Text.Contains("feat"))
                {
                    divider = txtArtist.Text.IndexOf("feat", StringComparison.Ordinal) - 1;
                }
                else if (txtArtist.Text.Contains("ft."))
                {
                    divider = txtArtist.Text.IndexOf("ft.", StringComparison.Ordinal) - 1;
                }
                else
                {
                    divider = txtArtist.Text.Length/2;
                    divider = txtArtist.Text.IndexOf(" ", divider, StringComparison.Ordinal);
                }
                if (divider <= 0)
                {
                    divider = txtArtist.Text.IndexOf(" ", StringComparison.Ordinal);
                }
                if (divider <= 0)
                {
                    MessageBox.Show("What do you want me to split?\nI can't find a space in the artist/band name!",
                                    Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    return;
                }
                txtArtist1.Visible = true;
                txtArtist2.Visible = true;
                txtArtist.Visible = false;
                txtArtist1.Text = txtArtist.Text.Substring(0, divider).Trim();
                txtArtist2.Text = txtArtist.Text.Substring(divider + 1, txtArtist.Text.Length - divider - 1).Trim();
                txtArtist.Text = "";
                txtArtist2.Focus();
                txtArtist2.SelectionStart = txtArtist2.Text.Length;
                SplitJoinArtist.Text = "JOIN";
            }
            else
            {
                txtArtist1.Visible = false;
                txtArtist2.Visible = false;
                txtArtist.Visible = true;
                txtArtist.Text = txtArtist1.Text.Trim() + " " + txtArtist2.Text.Trim();
                txtArtist1.Text = "";
                txtArtist2.Text = "";
                artist1 = 0;
                artist2 = 0;
                txtArtist.Focus();
                txtArtist.SelectionStart = txtArtist.Text.Length;
                SplitJoinArtist.Text = "SPLIT";
            }
            picVisualizer.Invalidate();
        }

        private void SplitJoinSong_TextChanged(object sender, EventArgs e)
        {
            toolTip1.SetToolTip(SplitJoinSong,SplitJoinSong.Text == "SPLIT"? "Click here to split the name of the song into two lines": "Click here to join the two lines into one");
        }

        private void SplitJoinArtist_TextChanged(object sender, EventArgs e)
        {
            toolTip1.SetToolTip(SplitJoinArtist,SplitJoinArtist.Text == "SPLIT"? "Click here to split the artist / band name into two lines": "Click here to join the two lines into one");
        }

        private void CheckLoadFonts()
        {
            calibriToolStrip.Enabled = isFontAvailable(new string[] { "Calibri" });
            tahomaToolStrip.Enabled = isFontAvailable(new string[] { "Tahoma" });
            timesNewRomanToolStrip.Enabled = isFontAvailable(new string[] { "Times New Roman" });
            verdanaToolStrip.Enabled = isFontAvailable(new string[] { "Verdana" });
            segoeUIToolStrip.Enabled = isFontAvailable(new string[] { "Segoe UI" });
            myriadProToolStrip.Enabled = isFontAvailable(new string[] { "Myriad Pro", "Myriad Pro Bold", "MyriadPro-Bold" }, true);

            if (File.Exists(Application.StartupPath + "\\res\\font.txt"))
            {
                var sr = new StreamReader(Application.StartupPath + "\\res\\font.txt");
                var fontName = Tools.GetConfigString(sr.ReadLine()).Replace("\"","");
                sr.Dispose();

                if (isFontAvailable(new string[] { fontName }))
                {
                    customFontToolStrip.Text = "Custom Font: " + fontName;
                    customFontToolStrip.Visible = true;
                    customFontToolStrip.Checked = true;
                    CustomFontName = fontName;
                }
                else
                {
                    MessageBox.Show("Found custom font file font.txt and it's asking for font '" + fontName +
                        "'\nbut Windows is telling me that font is not installed on your system\nPlease make sure the font name is spelled correctly and that it is actually installed on your machine",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            }

            switch (ActiveFont)
            {
                case "Myriad Pro":
                case "Myriad Pro Bold":
                case "MyriadPro-Bold":
                    myriadProToolStrip.Checked = true;
                    break;
                case "Calibri":
                    calibriToolStrip.Checked = true;
                    break;
                case "Tahoma":
                    tahomaToolStrip.Checked = true;
                    break;
                case "Times New Roman":
                    timesNewRomanToolStrip.Checked = true;
                    break;
                case "Verdana":
                    verdanaToolStrip.Checked = true;
                    break;
                case "Segoe UI":
                    segoeUIToolStrip.Checked = true;
                    break;
                default:
                    calibriToolStrip.Checked = true;
                    break;
            }            
        }

        private void LoadConfig()
        {
            if (!File.Exists(config)) return;
            var preview = true;
            var loop = true;
            var autoplay = false;
            var sr = new StreamReader(config);
            try
            {
                radioImgur.Checked = sr.ReadLine().Contains("True");
                radioLocal.Checked = sr.ReadLine().Contains("True") && !radioImgur.Checked;
                preview = sr.ReadLine().Contains("True");
                loop = sr.ReadLine().Contains("True");
                autoplay = sr.ReadLine().Contains("True");
                VolumeLevel = Convert.ToDouble(Tools.GetConfigString(sr.ReadLine()));
                sr.ReadLine();//no longer used
                UserProfile = Tools.GetConfigString(sr.ReadLine());
                autoloadLastProfile.Checked = sr.ReadLine().Contains("True");
                ActiveFont = Tools.GetConfigString(sr.ReadLine());
            }
            catch (Exception)
            {}
            sr.Dispose();
            if (preview)
            {
                picPreview.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\dopreview.png");
            }
            else
            {
                UpdateInfoPreview();
            }
            if (loop)
            {
                picLoop.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\loop.png");
            }
            else
            {
                UpdateInfoLoop();
            }
            if (autoplay)
            {
                picAutoPlay.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\autoplay.png");
            }
            else
            {
                UpdateInfoAutoPlay();
            }
            if (autoloadLastProfile.Checked && !string.IsNullOrWhiteSpace(UserProfile) && File.Exists(UserProfile))
            {
                loadProfile();
            }
        }

        private void SaveConfig()
        {
            var sw = new StreamWriter(config, false);
            sw.WriteLine("SaveToImgur=" + radioImgur.Checked);
            sw.WriteLine("SaveLocally=" + radioLocal.Checked);
            sw.WriteLine("PlayPreviewOnly=" + (picPreview.Tag.ToString() == "preview"));
            sw.WriteLine("LoopPlayback=" + (picLoop.Tag.ToString() == "loop"));
            sw.WriteLine("AutoPlay=" + (picAutoPlay.Tag.ToString() == "autoplay"));
            sw.WriteLine("VolumeLevel=" + VolumeLevel);
            sw.WriteLine("SpectrumID=0");
            sw.WriteLine("LastUsedProfile=" + (autoloadLastProfile.Checked ? UserProfile : ""));
            sw.WriteLine("AutoLoadProfile=" + autoloadLastProfile.Checked);
            sw.WriteLine("ActiveFont=" + ActiveFont);
            sw.Dispose();
        }

        private async void Visualizer_Shown(object sender, EventArgs e)
        {
            try
            {
                await doImages().ConfigureAwait(true);
                LoadConfig();
                Application.DoEvents();
                CheckLoadFonts();

                if (!string.IsNullOrWhiteSpace(inputFile))
                {
                    await LoadInputAsync(inputFile).ConfigureAwait(true);
                }

                var themes_folder = Application.StartupPath + "\\res\\vis_themes\\";
                switch (DateTime.Now.Month)
                {
                    case 1:
                        if (DateTime.Now.Day < 6 && File.Exists(themes_folder + "newyears_button.png"))
                        {
                            ThemeName = "newyears";
                        }
                        break;
                    case 2:
                        if (DateTime.Now.Day > 19) return;
                        if (File.Exists(themes_folder + "love_button.png"))
                        {
                            ThemeName = "love";
                        }
                        break;
                    case 3:
                        if (DateTime.Now.Day > 22) return;
                        if (File.Exists(themes_folder + "stpaddy_button.png"))
                        {
                            ThemeName = "stpaddy";
                        }
                        break;
                    case 5:
                        if (DateTime.Now.Day > 22) return;
                        if (File.Exists(themes_folder + "norway_button.png"))
                        {
                            ThemeName = "norway";
                        }
                        break;
                    case 6:
                        if (DateTime.Now.Day > 20 && File.Exists(themes_folder + "freedom_button.png"))
                        {
                            ThemeName = "freedom";
                        }
                        else if (File.Exists(themes_folder + "summer_button.png"))
                        {
                            ThemeName = "summer";
                        }
                        break;
                    case 7:
                        if (DateTime.Now.Day > 9 && File.Exists(themes_folder + "summer_button.png"))
                        {
                            ThemeName = "summer";
                        }
                        else if (File.Exists(themes_folder + "freedom_button.png"))
                        {
                            ThemeName = "freedom";
                        }
                        break;
                    case 8:
                        if (File.Exists(themes_folder + "freedom_button.png"))
                        {
                            ThemeName = "freedom";
                        }
                        break;
                    case 10:
                        if (File.Exists(themes_folder + "spooky_button.png"))
                        {
                            ThemeName = "spooky";
                        }
                        break;
                    case 11:
                        if (DateTime.Now.Day < 6 && File.Exists(themes_folder + "spooky_button.png"))
                        {
                            ThemeName = "spooky";
                        }
                        break;
                    case 12:
                        if (DateTime.Now.Day < 25 && File.Exists(themes_folder + "xmas_button.png"))
                        {
                            ThemeName = "xmas";
                        }
                        else if (File.Exists(themes_folder + "newyears_button.png"))
                        {
                            ThemeName = "newyears";
                        }
                        break;
                }
                picVisualizer.Invalidate();

                if (!string.IsNullOrWhiteSpace(ThemeName))
                {
                    try
                    {
                        picShowTheme.Image = Tools.NemoLoadImage(themes_folder + ThemeName + "_button.png");
                        picShowTheme.Visible = true;
                        UseOverlay = true;
                        picVisualizer.Invalidate();
                    }
                    catch (Exception)
                    {
                        MessageBox.Show("Error loading theme button image + " + ThemeName +
                            "_button.png\nMake sure the files are named correctly and the files are in the res\\vis_themes\\ directory", Text,
                            MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                        ThemeName = "";
                    }
                }                
            }    
            catch { }
        }

        private void GetLogo(string image_path)
        {
            if ((!image_path.Contains(".jpg") && !image_path.Contains(".bmp") && !image_path.Contains(".png") &&
                 !image_path.Contains(".jpeg")) || image_path.Contains(".png_xbox") || image_path.Contains(".png_wii"))
                return;
            picLogo.BorderStyle = BorderStyle.None;
            RESOURCE_AUTHOR_LOGO = Tools.NemoLoadImage(image_path);
            Tools.CurrentFolder = Path.GetDirectoryName(image_path);
            picVisualizer.Invalidate();
        }

        private void picLogo_MouseMove(object sender, MouseEventArgs e)
        {
            if (picLogo.Cursor != Cursors.NoMove2D) return;
            if (MousePosition.X != mouseX)
            {
                if (MousePosition.X > mouseX)
                {
                    picLogo.Left = picLogo.Left + (MousePosition.X - mouseX);
                }
                else if (MousePosition.X < mouseX)
                {
                    picLogo.Left = picLogo.Left - (mouseX - MousePosition.X);
                }
                mouseX = MousePosition.X;
            }
            if (MousePosition.Y != mouseY)
            {
                if (MousePosition.Y > mouseY)
                {
                    picLogo.Top = picLogo.Top + (MousePosition.Y - mouseY);
                }
                else if (MousePosition.Y < mouseY)
                {
                    picLogo.Top = picLogo.Top - (mouseY - MousePosition.Y);
                }
                mouseY = MousePosition.Y;
            }
            if (picLogo.Top < (-1 * picLogo.Height) + 5)
            {
                picLogo.Top = (-1 * picLogo.Height) + 5;
            }
            else if (picLogo.Top > picAlbumArt.Height - 5)
            {
                picLogo.Top = picAlbumArt.Height - 5;
            }
            if (picLogo.Left < (-1 * picLogo.Width) + 5)
            {
                picLogo.Left = (-1 * picLogo.Width) + 5;
            }
            else if (picLogo.Left > picAlbumArt.Width - 5)
            {
                picLogo.Left = picAlbumArt.Width - 5;
            }
            picVisualizer.Invalidate();
        }

        private void clearLogoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RESOURCE_AUTHOR_LOGO = null;
            picLogo.BorderStyle = BorderStyle.Fixed3D;
            picLogo.Location = logoLocation;
            picVisualizer.Invalidate();
        }
        
        private void txtYear2_TextChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
            if (reset) return;
            MeasureAlbum();
        }

        private void TextBoxSelectAll(object sender, EventArgs e)
        {
            var tb = (TextBox) sender;
            tb.SelectAll();
        }
        
        private void picLogo_DragDrop(object sender, DragEventArgs e)
        {
            var files = (string[]) e.Data.GetData(DataFormats.FileDrop);
            GetLogo(files[0]);
        }

        private void cboRating_SelectedIndexChanged(object sender, EventArgs e)
        {
            switch (cboRating.SelectedIndex + 1)
            {
                case 1:
                    Rating = "FF";
                    RatingColor = Color.LimeGreen;
                    break;
                case 2:
                    Rating = "SR";
                    RatingColor = Color.Yellow;
                    break;
                case 3:
                    Rating = "M";
                    RatingColor = Color.Red;
                    break;
                case 4:
                    Rating = "";
                    break;
            }            
            picVisualizer.Invalidate();
        }

        private void chkRating_CheckedChanged(object sender, EventArgs e)
        {
            cboRating.Enabled = chkRating.Checked;            
            picVisualizer.Invalidate();
        }
        
        private void picImage_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            getImage("");
        }

        private void picLock_MouseClick(object sender, MouseEventArgs e)
        {
            var selector = new ThemeSelector(this);
            selector.ShowDialog();
        }

        public void UpdateTheme()
        {
            UseOverlay = true;
            picShowTheme.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\vis_themes\\" + ThemeName + "_button.png");
            RESOURCE_THEME = Tools.NemoLoadImage(Application.StartupPath + "\\res\\vis_themes\\" + ThemeName + "_overlay.png");
            picShowTheme.Visible = true;
            picVisualizer.Invalidate();
        }

        private void picSpecial_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            RESOURCE_THEME = Tools.NemoLoadImage(Application.StartupPath + "\\res\\vis_themes\\" + ThemeName + "_overlay.png");
            UseOverlay = !UseOverlay;
            picVisualizer.Invalidate();
        }
                        
        private void proGuitar_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            proGuitar.Tag = proGuitar.Tag.ToString() == "1" ? proGuitar.Tag = "0" : proGuitar.Tag = "1";
            picVisualizer.Invalidate();
        }

        private void proBass_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            proBass.Tag = proBass.Tag.ToString() == "1" ? proBass.Tag = "0" : proBass.Tag = "1";
            picVisualizer.Invalidate();
        }

        private void pic2x_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            pic2x.Tag = pic2x.Tag.ToString() == "1" ? pic2x.Tag = "0" : pic2x.Tag = "1";
            picVisualizer.Invalidate();
        }

        private void picHarm_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            switch (intVocals)
            {
                case 1:
                    intVocals = 2;
                    break;
                case 2:
                    intVocals = 3;
                    break;
                default:
                    intVocals = 1;
                    break;
            }
            picVisualizer.Invalidate();
        }

        private void proKeys_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            proKeys.Tag = proKeys.Tag.ToString() == "1" ? proKeys.Tag = "0" : proKeys.Tag = "1";
            picVisualizer.Invalidate();
        }
        
        private void picGenreDown_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            genreY = 130f;
            picVisualizer.Invalidate();
        }

        private void picGenreUp_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (string.IsNullOrWhiteSpace(txtAlbum.Text))
            {
                genreY = albumY;
            }
            picVisualizer.Invalidate();
        }

        private void artistJoystick_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (string.IsNullOrWhiteSpace(txtArtist.Text) && string.IsNullOrWhiteSpace(txtArtist1.Text) && string.IsNullOrWhiteSpace(txtArtist2.Text)) return;
            mouseX = MousePosition.X;
            mouseY = MousePosition.Y;
            if (artistJoystick.Cursor == Cursors.Hand)
            {
                artistJoystick.Image = null;
                artistJoystick.Cursor = Cursors.NoMove2D;
            }
            else if (artistJoystick.Cursor == Cursors.NoMove2D)
            {
                artistJoystick.Cursor = Cursors.Hand;
                artistJoystick.Image = Resources.moveall;
            }
        }

        private void songJoystick_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (string.IsNullOrWhiteSpace(txtSong.Text) && string.IsNullOrWhiteSpace(txtSong1.Text) && string.IsNullOrWhiteSpace(txtSong2.Text)) return;
            mouseX = MousePosition.X;
            mouseY = MousePosition.Y;
            if (songJoystick.Cursor == Cursors.Hand)
            {
                songJoystick.Image = null;
                songJoystick.Cursor = Cursors.NoMove2D;
            }
            else if (songJoystick.Cursor == Cursors.NoMove2D)
            {
                songJoystick.Cursor = Cursors.Hand;
                songJoystick.Image = Resources.moveall;
            }
        }             
        
        private void UncheckAllFonts(ToolStripMenuItem menu)
        {
            myriadProToolStrip.Checked = false;
            calibriToolStrip.Checked = false;
            tahomaToolStrip.Checked = false;
            timesNewRomanToolStrip.Checked = false;
            customFontToolStrip.Checked = false;
            verdanaToolStrip.Checked = false;
            segoeUIToolStrip.Checked = false;
            menu.Checked = true;
            picVisualizer.Invalidate();
        }

        private void calibriToolStrip_Click(object sender, EventArgs e)
        {
            ActiveFont = "Calibri";
            UncheckAllFonts((ToolStripMenuItem)sender);
        }

        private void tahomaToolStrip_Click(object sender, EventArgs e)
        {
            ActiveFont = "Tahoma";
            UncheckAllFonts((ToolStripMenuItem)sender);
        }

        private void timesNewRomanToolStrip_Click(object sender, EventArgs e)
        {
            ActiveFont = "Times New Roman";
            UncheckAllFonts((ToolStripMenuItem)sender);
        }

        private void customFontToolStrip_Click(object sender, EventArgs e)
        {
            ActiveFont = CustomFontName;
            UncheckAllFonts((ToolStripMenuItem)sender);
        }

        private void myriadProToolStrip_Click(object sender, EventArgs e)
        {
            if (isFontAvailable(new string[] { "Myriad Pro", "Myriad Pro Bold", "MyriadPro-Bold" }, true))
            {
                UncheckAllFonts((ToolStripMenuItem)sender);
            }
            else
            {
                if (MessageBox.Show("Myriad Pro Bold is our default font, but Windows is telling me it's not installed on your system\nClick 'OK' to open the /res folder, then install 'nautilus.otf' and restart Nautilus\nClick 'Cancel' to go back and choose a different font",
                        Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Information) == DialogResult.OK)
                {
                    Process.Start(Application.StartupPath + "\\res\\");
                }
            }
        }

        private void StopPlayback(bool Pause = false)
        {
            PlaybackTimer.Enabled = false;

            try
            {
                if (Pause)
                {
                    if (!Bass.BASS_ChannelPause(BassMixer))
                    {
                        MessageBox.Show(
                            "Error pausing playback\n" +
                            Bass.BASS_ErrorGetCode());
                    }
                }
                else
                {
                    StopBASS();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }

            StopSongVideo(Pause);

            picPlayPause.Image = Tools.NemoLoadImage(
                Application.StartupPath + "\\res\\play\\play.png");

            picPlayPause.Tag = "play";
        }

        private void StopBASS()
        {
            try
            {
                if (BassMixer != 0)
                {
                    Bass.BASS_ChannelStop(BassMixer);
                    Bass.BASS_StreamFree(BassMixer);
                }

                // Avoid freeing the same stream twice.
                var streams = new HashSet<int>(BassStreams);

                if (BassStream != 0)
                {
                    streams.Add(BassStream);
                }

                foreach (var stream in streams)
                {
                    if (stream != 0)
                    {
                        Bass.BASS_StreamFree(stream);
                    }
                }

                if (BASS_INIT)
                {
                    Bass.BASS_Free();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error stopping BASS: " + ex);
            }
            finally
            {
                BassMixer = 0;
                BassStream = 0;
                BassStreams.Clear();

                BASS_INIT = false;
                picSpect.Image = null;
            }
        }

        private void SetPlayLocation(double time, bool setVideo = true)
        {
            if (time < 0)
            {
                time = 0.0;
            }
            if (isOpus || isOgg || isMP3 || isWAV || isBandFuse)
            {
                foreach (var stream in BassStreams)
                {
                    try
                    {
                        BassMix.BASS_Mixer_ChannelSetPosition(stream, Bass.BASS_ChannelSeconds2Bytes(stream, time));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error setting play location: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            else
            {
                try
                {
                    BassMix.BASS_Mixer_ChannelSetPosition(BassStream, Bass.BASS_ChannelSeconds2Bytes(BassStream, time));
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error setting play location: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }               
            }
            if (!setVideo) return;
            SynchronizeSongVideo(
                time,
                Bass.BASS_ChannelIsActive(BassMixer) ==
                    BASSActive.BASS_ACTIVE_PLAYING,
                true);
        }

        private string GetStemsToPlay()
        {
            var stems = "";
            if (PlayDrums)
            {
                stems += "drums|";
            }
            if (PlayBass)
            {
                stems += "bass|";
            }
            if (PlayGuitar)
            {
                stems += "guitar|";
            }
            if (PlayVocals)
            {
                stems += "vocals|";
            }
            if (PlayKeys)
            {
                stems += "keys|";
            }
            if (PlayBacking)
            {
                stems += "backing|";
            }
            if (PlayCrowd)
            {
                stems += "crowd";
            }
            return stems;
        }

        private void InitBass()
        {
            if (BASS_INIT) return;
            //initialize BASS.NET
            if (!Bass.BASS_Init(-1, 44100, BASSInit.BASS_DEVICE_DEFAULT, Handle))
            {
                if (Bass.BASS_ErrorGetCode() == BASSError.BASS_ERROR_ALREADY)
                {
                    BASS_INIT = true;
                    return;
                }
                MessageBox.Show("Error initializing BASS.NET\n" + Bass.BASS_ErrorGetCode());
                return;
            }
            Bass.BASS_SetConfig(BASSConfig.BASS_CONFIG_BUFFER, BassBuffer);
            Bass.BASS_SetConfig(BASSConfig.BASS_CONFIG_UPDATEPERIOD, 50);
            BASS_INIT = true;
        }


        private string GetPowerGigAudioPath(string xmlPath)
        {
            if (string.IsNullOrEmpty(xmlPath) || !File.Exists(xmlPath))
                return "";

            string folder = Path.GetDirectoryName(xmlPath);
            string songName = Path.GetFileNameWithoutExtension(xmlPath);

            try
            {
                var doc = XDocument.Load(xmlPath);

                var combinedAudio = doc.Descendants()
                    .FirstOrDefault(x => x.Name.LocalName == "combined_audio");

                string filename = (string)combinedAudio?.Attribute("xbox360_file");

                if (!string.IsNullOrWhiteSpace(filename))
                {
                    filename = Path.GetFileName(filename);

                    // Remove packaging suffix, e.g. .xma.e.2 -> .xma
                    int index = filename.IndexOf(
                        ".xma.", StringComparison.OrdinalIgnoreCase);

                    if (index >= 0)
                    {
                        filename = filename.Substring(0, index + 4);
                    }

                    string audioPath = Path.Combine(folder, filename);

                    if (File.Exists(audioPath))
                        return audioPath;

                    // Account for alternate extracted filenames.
                    if (filename.EndsWith("_all_new.xma", StringComparison.OrdinalIgnoreCase))
                    {
                        audioPath = Path.Combine(folder, filename);

                        if (File.Exists(audioPath))
                            return audioPath;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("PowerGig audio metadata: " + ex.Message);
            }

            // Fall back to our original naming convention.
            string[] candidates =
            {
                songName + "_all.xma",
                songName + "_all_new.xma"
            };

            foreach (string candidate in candidates)
            {
                string audioPath = Path.Combine(folder, candidate);

                if (File.Exists(audioPath))
                    return audioPath;
            }

            return "";
        }

        private void ReadOptionalGameLyrics(
    SongData song, string midi)
        {
            MIDITools.Initialize(true);
            lblLyrics.Visible = false;

            if (!HasMidiHeader(midi))
                return;

            try
            {
                if (!MIDITools.ReadMIDIFile(midi, 170, true))
                    return;

                song.BPM = MIDITools.MIDIInfo.AverageBPM;

                lblLyrics.Visible =
                    MIDITools.LyricsVocals.Lyrics.Any() &&
                    MIDITools.PhrasesVocals.Phrases.Any();

                if (lblLyrics.Visible)
                {
                    song.VocalsDiff = Math.Max(1, song.VocalsDiff);
                    song.VocalParts = 1;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("MIDI lyrics: " + ex.Message);

                MIDITools.Initialize(true);
                lblLyrics.Visible = false;
            }
        }

        private async Task StartPlayback(bool ignorePlaybackInstruments = false)
        {
            InitBass();
            var xma = powerGigAudioPath;
            var isXMA = !string.IsNullOrEmpty(xma) && File.Exists(xma);
            var isDJHero = !string.IsNullOrEmpty(djHeroAudioPath) &&
               File.Exists(djHeroAudioPath);

            if (!isOpus && !isOgg && !isMP3 && !isWAV && !isBandFuse)
            {
                if (!isFortniteMultichannel &&
                    !isWEM &&
                    !isXMA &&
                    !isDJHero &&
                    (nautilus3.PlayingSongOggData == null ||
                     nautilus3.PlayingSongOggData.Count() == 0))
                {
                    MessageBox.Show("Couldn't play back that audio file, sorry", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    StopPlayback();
                    return;
                }

                if (isDJHero)
                {
                    if (BassStream == 0)
                    {
                        BassStream = BASS_VGMSTREAM_StreamCreate(
                            djHeroAudioPath,
                            BASSFlag.BASS_STREAM_DECODE |
                            BASSFlag.BASS_SAMPLE_FLOAT);
                    }
                }
                else if (isFortniteMultichannel)
                {
                    BassStream = CreateFortniteAudioStream(
                                        fortniteAudioPath);

                    if (BassStream == 0)
                    {
                        MessageBox.Show(
                            "Error opening Fortnite audio:\n" +
                            Bass.BASS_ErrorGetCode());

                        StopPlayback();
                        return;
                    }
                }
                else if (isXMA && File.Exists(xma))
                {
                    BassStream = BASS_VGMSTREAM_StreamCreate(xma, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_SAMPLE_FLOAT);
                }
                else if (isWEM)
                {
                    if (File.Exists(rsAudioFile))
                    {
                        try
                        {
                            BassStream = BASS_VGMSTREAM_StreamCreate(rsAudioFile, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_SAMPLE_FLOAT);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Error: " + ex.ToString());
                        }                                              
                    }
                }
                else
                {
                    BassStream = Bass.BASS_StreamCreateFile(nautilus3.GetOggStreamIntPtr(), 0L, nautilus3.PlayingSongOggData.Length, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_SAMPLE_FLOAT);
                }
                var channel_info = Bass.BASS_ChannelGetInfo(BassStream);
                if (channel_info == null)
                {
                    MessageBox.Show("Error getting stream info\n\nBASS status: " + Bass.BASS_ErrorGetCode(), Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    return;
                }
                // create a stereo mixer with same frequency rate as the input file
                if (exportYARGAudio.Checked && isYARG)
                {
                    BassMixer = BassMix.BASS_Mixer_StreamCreate(channel_info.freq, 2, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_MIXER_END);
                }
                else if ((exportFNFAudio.Checked && isFortniteMultichannel) ||
                    (exportPowerGigAudio.Checked && isXMA))
                {
                    BassMixer = BassMix.BASS_Mixer_StreamCreate(channel_info.freq, 2, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_MIXER_END);
                }                
                else
                {
                    BassMixer = BassMix.BASS_Mixer_StreamCreate(channel_info.freq, 2, BASSFlag.BASS_MIXER_END);
                }
                BassMix.BASS_Mixer_StreamAddChannel(BassMixer, BassStream, BASSFlag.BASS_MIXER_MATRIX);

                var matrix = new float[2, channel_info.chans];
                var splitter = new MoggSplitter();

                if (isDJHero)
                {
                    matrix = splitter.GetChannelMatrix(
                        Parser.Songs[0],
                        channel_info.chans,
                        GetStemsToPlay(),
                        2,
                        false);
                }
                else if (isWEM)
                {
                    Parser.Songs[0].ChannelsDrums = 0;
                    Parser.Songs[0].ChannelsDrumsStart = 0;
                    Parser.Songs[0].ChannelsVocals = 0;
                    Parser.Songs[0].ChannelsVocalsStart = 0;
                    Parser.Songs[0].ChannelsGuitar = 0;
                    Parser.Songs[0].ChannelsGuitarStart = 0;
                    Parser.Songs[0].ChannelsBass = 0;
                    Parser.Songs[0].ChannelsBassStart = 0;
                    Parser.Songs[0].ChannelsKeys = 0;
                    Parser.Songs[0].ChannelsKeysStart = 0;
                    Parser.Songs[0].ChannelsCrowd = 0;
                    Parser.Songs[0].ChannelsTotal = channel_info.chans;
                    Parser.Songs[0].AttenuationValues = "";
                    Parser.Songs[0].PanningValues = "";

                    var len = Bass.BASS_ChannelGetLength(BassStream);

                    if (len > 0)
                    {
                        var totaltime = Bass.BASS_ChannelBytes2Seconds(
                            BassStream, len);

                        Parser.Songs[0].Length = (int)Math.Round(
                            totaltime * 1000.0);
                    }                   

                    lblSongLength.Text = Parser.GetSongDuration(Parser.Songs[0].Length.ToString(CultureInfo.InvariantCulture));
                    matrix = splitter.GetChannelMatrix(Parser.Songs[0], channel_info.chans, GetStemsToPlay());
                }
                else
                {
                    matrix = splitter.GetChannelMatrix(Parser.Songs[0], channel_info.chans, GetStemsToPlay());
                }                
                BassMix.BASS_Mixer_ChannelSetMatrix(BassStream, matrix);                
            }                   
            else
            {
                if (!PrepMixerCH(ignorePlaybackInstruments))
                {
                    StopPlayback();
                    return;
                }
            }

            if ((exportYARGAudio.Checked && isYARG) ||  (exportFNFAudio.Checked && isFNF))
            {
                await SaveAudioToFile(isFortniteMultichannel || isYARG).ConfigureAwait(true);
                return;
            }

            if ((isGHWTDE && isMP3 && exportGHWTDEAudio.Checked) || (isXMA && exportPowerGigAudio.Checked && !isBandFuse) || (isBandFuse && exportBandFuseAudio.Checked))
            {
                await SaveAudioToFile().ConfigureAwait(true);
                return;
            }

            //apply volume correction to entire track
            SetPlayLocation(PlaybackSeconds, false);
            var track_vol = (float)Utils.DBToLevel(Convert.ToDouble(-1 * VolumeLevel), 1.0);
            if (picPreview.Tag.ToString() == "preview")
            {
                double previewStart =
                isBandFuse || isGHWTDE
                    ? 30.0
                    : Parser.Songs[0].PreviewStart / 1000.0;
                if (PlaybackSeconds >= previewStart && PlaybackSeconds <= previewStart + FadeTime && !volSlide)
                {
                    Bass.BASS_ChannelSetAttribute(BassMixer, BASSAttribute.BASS_ATTRIB_VOL, 0);
                    Bass.BASS_ChannelSlideAttribute(BassMixer, BASSAttribute.BASS_ATTRIB_VOL, track_vol, (int)(FadeTime * 1000));
                    volSlide = true;
                }
            }         
            else
            {
                volSlide = false;
            }
            if (!volSlide)
            {
                Bass.BASS_ChannelSetAttribute(BassMixer, BASSAttribute.BASS_ATTRIB_VOL, track_vol);
            }
                        
            SetPlayLocation(PlaybackSeconds, false);
            UpdateTime();
            //start mix playback
            Bass.BASS_ChannelPlay(BassMixer, false);
            PlayVideo();
            PlaybackTimer.Enabled = true;
            picPlayPause.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\pause.png");
            picPlayPause.Tag = "pause";
        }

        private void PlayVideo()
        {
            SynchronizeSongVideo(
                PlaybackSeconds, true, true);
        }               

        private async Task SaveAudioToFile(bool isMOGG = false)
        {            
            int encoder = 0;
            var fileOutput = new SaveFileDialog
            {
                Filter = "FLAC Audio (*.flac)|*.flac|MP3 Audio (*.mp3)|*.mp3|OGG Audio (*.ogg)|*.ogg|OPUS Audio (*.opus)|*.opus|WAV Audio (*.wav)|.*wav",
                Title = "Where should I save the audio file to?",
                FileName = Parser.Songs[0].Artist + " - " + Parser.Songs[0].Name,
                InitialDirectory = Environment.CurrentDirectory,
            };           
            
            if (fileOutput.ShowDialog() == DialogResult.OK)
            {
                if (isMOGG)
                {
                    BassMix.BASS_Mixer_ChannelSetPosition(BassStream, Bass.BASS_ChannelSeconds2Bytes(BassStream, 0));
                }
                else
                {
                    foreach (var stream in BassStreams)
                    {
                        BassMix.BASS_Mixer_ChannelSetPosition(stream, Bass.BASS_ChannelSeconds2Bytes(stream, 0));
                    }
                }
                var artworkPath = picAlbumArt.Tag as string;

                var pictureArgument = File.Exists(artworkPath)
                    ? $" --picture \"{artworkPath}\""
                    : "";

                var mp3PictureArgument = File.Exists(artworkPath)
                    ? $" --ti \"{artworkPath}\""
                    : "";
                string arg = "";                
                switch (fileOutput.FilterIndex)//starts count at 1 not 0
                {
                    default:
                    case 1://Flac:
                        arg = "--compression-level-5 --fast -T \"TITLE=" + Parser.Songs[0].Name + "\" -T \"ARTIST=" + Parser.Songs[0].Artist + "\" -T \"GENRE=" + Parser.Songs[0].Genre + "\" -T \"YEAR=" + Parser.Songs[0].YearReleased + "\" -T \"TRACKNUMBER=" + Parser.Songs[0].TrackNumber + "\" -T \"ALBUM=" + Parser.Songs[0].Album + "\" -T \"COMMENT=Made by Nemo\"";
                        arg += pictureArgument;
                        encoder = BassEnc_Flac.BASS_Encode_FLAC_StartFile(BassMixer, arg, BASSEncode.BASS_ENCODE_DEFAULT | BASSEncode.BASS_ENCODE_AUTOFREE, fileOutput.FileName);
                        break;
                    case 2://MP3:
                        arg = "-b 320 --add-id3v2 --ignore-tag-errors --tt \"" + Parser.Songs[0].Name + "\" --ta \"" + Parser.Songs[0].Artist + "\" --ty " + Parser.Songs[0].YearReleased + " --tg \"" + Parser.Songs[0].Genre + "\" --tl \"" + Parser.Songs[0].Album + "\" --tn \"" + Parser.Songs[0].TrackNumber + "\" --tc \"Made by Nemo\"";
                        arg += mp3PictureArgument;
                        encoder = BassEnc_Mp3.BASS_Encode_MP3_StartFile(BassMixer, arg, BASSEncode.BASS_UNICODE | BASSEncode.BASS_ENCODE_AUTOFREE, fileOutput.FileName);
                        break;
                    case 3://Ogg:
                        arg = "-q 5 -t \"" + Parser.Songs[0].Name + "\" -a \"" + Parser.Songs[0].Artist + "\" -G \"" + Parser.Songs[0].Genre + "\" -d \"" + Parser.Songs[0].YearReleased + "\" -I \"" + Parser.Songs[0].Album + "\" -N \"" + Parser.Songs[0].TrackNumber + "\" -c \"COMMENT=Made by Nemo\"";
                        arg += pictureArgument;
                        encoder = BassEnc_Ogg.BASS_Encode_OGG_StartFile(BassMixer, arg, BASSEncode.BASS_ENCODE_AUTOFREE, fileOutput.FileName);
                        break;
                    case 4://Opus:
                        arg = "--vbr --music --title \"" + Parser.Songs[0].Name + "\" --artist \"" + Parser.Songs[0].Artist + "\" --album \"" + Parser.Songs[0].Album + "\" --genre \"" + Parser.Songs[0].Genre + "\" --date \"" + Parser.Songs[0].YearReleased + "\" --tracknumber \"" + Parser.Songs[0].TrackNumber + "\" --comment COMMENT=\"Made by Nemo\"";
                        arg += pictureArgument;
                        encoder = BassEnc_Opus.BASS_Encode_OPUS_StartFile(BassMixer, arg, BASSEncode.BASS_ENCODE_DEFAULT | BASSEncode.BASS_ENCODE_AUTOFREE, fileOutput.FileName);
                        break;
                    case 5://WAV:
                        encoder = BassEnc.BASS_Encode_Start(BassMixer, fileOutput.FileName, BASSEncode.BASS_ENCODE_PCM | BASSEncode.BASS_ENCODE_AUTOFREE, null, IntPtr.Zero);
                        break;
                }
                while (true)
                {
                    var buffer = new byte[20000];
                    var c = Bass.BASS_ChannelGetData(BassMixer, buffer, buffer.Length);
                    if (c <= 0) break;
                }
                BassEnc.BASS_Encode_Stop(encoder);
                if (File.Exists(fileOutput.FileName))
                {
                    Process.Start("explorer.exe", "/select, \"" + fileOutput.FileName + "\"");
                }
                Environment.CurrentDirectory = Path.GetDirectoryName(fileOutput.FileName);

                await loadDefaults().ConfigureAwait(true);
            }
        }        

        private async Task ProcessAudio()
        {
            //analyze mogg file for length if not present in DTA
            if (Parser.Songs[0].Length == 0 && nautilus3.PlayingSongOggData != null && nautilus3.PlayingSongOggData.Count() > 0)
            {
                try
                {
                    InitBass();
                    var stream = Bass.BASS_StreamCreateFile(nautilus3.GetOggStreamIntPtr(), 0L, nautilus3.PlayingSongOggData.Length, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_SAMPLE_FLOAT);
                    var len = Bass.BASS_ChannelGetLength(stream);
                    var totaltime = Bass.BASS_ChannelBytes2Seconds(stream, len); // the total time length
                    Parser.Songs[0].Length = (int)(totaltime * 1000);
                    lblSongLength.Text = Parser.GetSongDuration(Parser.Songs[0].Length.ToString(CultureInfo.InvariantCulture));
                    txtTime.Text = lblSongLength.Text;
                    StopBASS();
                }
                catch (Exception)
                { }
            }
            if (nautilus3.PlayingSongOggData != null && nautilus3.PlayingSongOggData.Count() > 0)
            {
                picPlayPause.Cursor = Cursors.Hand;
                picStop.Cursor = Cursors.Hand;
                if (picAutoPlay.Tag.ToString() != "autoplay") return;
                PlaybackSeconds = Parser.Songs[0].PreviewStart == 0 || picPreview.Tag.ToString() == "song" ? 0 : (double)Parser.Songs[0].PreviewStart / 1000;
                await StartPlayback().ConfigureAwait(true);
            }
            else
            {
                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;
            }
        }

        private async void ChangePlaybackInstruments(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var pic = (PictureBox) sender;
            var enabled = true;
            var instrument = pic.Tag.ToString();
            switch (instrument)
            {
                case "drums":
                    PlayDrums = !PlayDrums;
                    enabled = PlayDrums;
                    break;
                case "bass":
                    PlayBass = !PlayBass;
                    enabled = PlayBass;
                    break;
                case "guitar":
                    PlayGuitar = !PlayGuitar;
                    enabled = PlayGuitar;
                    break;
                case "vocals":
                    PlayVocals = !PlayVocals;
                    enabled = PlayVocals;
                    break;
                case "keys":
                    PlayKeys = !PlayKeys;
                    enabled = PlayKeys;
                    break;
                case "crowd":
                    PlayCrowd = !PlayCrowd;
                    enabled = PlayCrowd;
                    break;
                case "backing":
                    PlayBacking = !PlayBacking;
                    enabled = PlayBacking;
                    break;
            }
            var iconName = isBandFuse && instrument == "keys"
                ? "guitar"
                : instrument;

            var image = Application.StartupPath +
                "\\res\\play\\" +
                (enabled ? "" : "no") +
                iconName + ".png";
            try
            {
                pic.Image = Tools.NemoLoadImage(image);
            }
            catch (Exception)
            {
                MessageBox.Show("There was an error loading the playback image:\n" + image + "\n\nMake sure you haven't deleted any files", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
            var trackName = isBandFuse && instrument == "keys"
                ? "Guitar 2"
                : instrument;

            toolTip1.SetToolTip(pic,
                (enabled ? "Disable" : "Enable") +
                " " + trackName + " track");

            if (!string.IsNullOrEmpty(djHeroAudioPath) &&
                BassStream != 0 &&
                BassMixer != 0)
            {
                var splitter = new MoggSplitter();

                var matrix = splitter.GetChannelMatrix(
                    Parser.Songs[0],
                    6,
                    GetStemsToPlay(),
                    2,
                    false);

                BassMix.BASS_Mixer_ChannelSetMatrix(BassStream, matrix);
                return;
            }

            if (picPlayPause.Tag.ToString() != "pause") return;

            StopPlayback();
            await StartPlayback(
            isOpus || isOgg || isMP3 || isWAV || isBandFuse)
            .ConfigureAwait(true);
        }
        
        private async void picPlayPause_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (picPlayPause.Cursor == Cursors.No)
            {
                MessageBox.Show("Can't play audio for this song, most likely it is encrypted", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }
            if (picPlayPause.Cursor == Cursors.WaitCursor)
            {
                MessageBox.Show("Please wait while I extract the audio from the CON file", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }
            if (!PlayDrums && !PlayBass && !PlayGuitar && !PlayKeys && !PlayVocals && !PlayCrowd && !PlayBacking)
            {
                MessageBox.Show("Enable at least one track to play", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return;
            }
            try
            {
                switch (Bass.BASS_ChannelIsActive(BassMixer))
                {
                    case BASSActive.BASS_ACTIVE_PLAYING:
                        StopPlayback(true);
                        UpdateTime();
                        break;
                    case BASSActive.BASS_ACTIVE_PAUSED:
                        Bass.BASS_ChannelPlay(BassMixer, false);
                        PlayVideo();
                        PlaybackTimer.Enabled = true;
                        picPlayPause.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\pause.png");
                        picPlayPause.Tag = "pause";
                        toolTip1.SetToolTip(picPlayPause, "Pause");
                        break;
                    default:
                        await StartPlayback().ConfigureAwait(true);                        
                        break;
                }
            }
            catch (Exception)
            {
                await StartPlayback().ConfigureAwait(true);
            }
        }

        private void StopSongVideo(bool pause)
        {
            Interlocked.Increment(ref _videoRequestVersion);

            if (!pause)
            {
                ShowSongVideo(false);
            }

            if (_videoCloseReady)
                return;

            _ = QueueVlcOperation(() =>
            {
                if (_currentVlcMedia == null)
                    return;

                if (pause)
                {
                    _mediaPlayer.SetPause(true);
                }
                else
                {
                    _mediaPlayer.Stop();
                }
            });
        }

        private async Task ClearSongVideoAsync()
        {
            _songVideoPath = null;

            Interlocked.Increment(ref _videoRequestVersion);

            ShowSongVideo(false);

            await QueueVlcOperation(() =>
            {
                if (_currentVlcMedia == null)
                    return;

                _mediaPlayer.Stop();
                _mediaPlayer.Media = null;

                _currentVlcMedia.Dispose();
                _currentVlcMedia = null;
            }).ConfigureAwait(true);

            videoIsFullScreen = false;
            videoView.Parent = picAlbumArt;
            videoView.Width = picAlbumArt.Width;
            videoView.Height = picAlbumArt.Height;
        }

        private void picStop_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (picPlayPause.Cursor == Cursors.No || picPlayPause.Cursor == Cursors.WaitCursor) return;
            StopPlayback();
            PlaybackSeconds = Parser.Songs[0].PreviewStart == 0 || picPreview.Tag.ToString() == "song" ? 0 : (double)Parser.Songs[0].PreviewStart / 1000;
            UpdateTime();
        }
        
        private void picLoop_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            UpdateInfoLoop();
        }

        private void UpdateInfoLoop()
        {
            if (picLoop.Tag.ToString() == "loop")
            {
                picLoop.Tag = "noloop";
                picLoop.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\loop_off.png");
                toolTip1.SetToolTip(picLoop, "Enable looping of playback");
            }
            else
            {
                picLoop.Tag = "loop";
                picLoop.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\loop.png");
                toolTip1.SetToolTip(picLoop, "Disable looping of playback");
            }
        }

        private void picAutoPlay_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            UpdateInfoAutoPlay();
        }

        private void UpdateInfoAutoPlay()
        {
            if (picAutoPlay.Tag.ToString() == "autoplay")
            {
                picAutoPlay.Tag = "noautoplay";
                picAutoPlay.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\autoplay_off.png");
                toolTip1.SetToolTip(picAutoPlay, "Enable auto-play");
            }
            else
            {
                picAutoPlay.Tag = "autoplay";
                picAutoPlay.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\autoplay.png");
                toolTip1.SetToolTip(picAutoPlay, "Disable auto-play");
            }
        }

        private void picPreview_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            UpdateInfoPreview();
            try
            {
                PlaybackSeconds = Parser.Songs[0].PreviewStart == 0 || picPreview.Tag.ToString() == "song" ? 0 : (double)Parser.Songs[0].PreviewStart / 1000;
                SetPlayLocation(PlaybackSeconds);
                UpdateTime();
            }
            catch (Exception)
            {
                PlaybackSeconds = 0;
            }
        }

        private void UpdateInfoPreview()
        {
            if (picPreview.Tag.ToString() == "preview")
            {
                picPreview.Tag = "song";
                picPreview.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\dosong.png");
                toolTip1.SetToolTip(picPreview, "Click to play in-game preview");
            }
            else
            {
                picPreview.Tag = "preview";
                picPreview.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\dopreview.png");
                toolTip1.SetToolTip(picPreview, "Click to play entire song");
            }
        }

        private void UpdateTime()
        {
            string time;
            if (PlaybackSeconds >= 3600)
            {
                var hours = (int)(PlaybackSeconds / 3600);
                var minutes = (int)(PlaybackSeconds - (hours * 3600));
                var seconds = (int)(PlaybackSeconds - (minutes * 60));
                time = hours + ":" + (minutes < 10 ? "0" : "") + minutes + ":" + (seconds < 10 ? "0" : "") + seconds;
            }
            else if (PlaybackSeconds >= 60)
            {
                var minutes = (int)(PlaybackSeconds / 60);
                var seconds = (int)(PlaybackSeconds - (minutes * 60));
                time = minutes + ":" + (seconds < 10 ? "0" : "") + seconds;
            }
            else
            {
                time = "0:" + (PlaybackSeconds < 10 ? "0" : "") + (int)PlaybackSeconds;
            }
            if (lblTime.InvokeRequired)
            {
                lblTime.Invoke(new MethodInvoker(() => lblTime.Text = time));
            }
            else
            {
                lblTime.Text = time;
            }
            if (picSlider.Cursor == Cursors.NoMoveHoriz || reset) return;
            var percent = PlaybackSeconds / ((double) (Parser.Songs[0].Length) / 1000);
            if (picSlider.InvokeRequired)
            {
                picSlider.Invoke(new MethodInvoker(() => picSlider.Left = (int)((picLine.Width - picSlider.Width) * percent)));
            }
            else
            {
                picSlider.Left = (int)((picLine.Width - picSlider.Width) * percent);
            }
        }

        private void picSlider_MouseDown(object sender, MouseEventArgs e)
        {
            picSlider.Cursor = Cursors.NoMoveHoriz;
            mouseX = MousePosition.X;
        }

        private void picSlider_MouseUp(object sender, MouseEventArgs e)
        {
            picSlider.Cursor = Cursors.Hand;
            ManualTimeSelection();
        }

        private void ManualTimeSelection()
        {
            picPreview.Tag = "song";
            picPreview.Image = Tools.NemoLoadImage(Application.StartupPath + "\\res\\play\\dosong.png");
            if (Bass.BASS_ChannelIsActive(BassMixer) == BASSActive.BASS_ACTIVE_PAUSED ||
                Bass.BASS_ChannelIsActive(BassMixer) == BASSActive.BASS_ACTIVE_PLAYING)
            {
                SetPlayLocation(PlaybackSeconds);
            }
        }

        private void picSlider_MouseMove(object sender, MouseEventArgs e)
        {
            if (picSlider.Cursor != Cursors.NoMoveHoriz) return;
            if (MousePosition.X != mouseX)
            {
                if (MousePosition.X > mouseX)
                {
                    picSlider.Left = picSlider.Left + (MousePosition.X - mouseX);
                }
                else if (MousePosition.X < mouseX)
                {
                    picSlider.Left = picSlider.Left - (mouseX - MousePosition.X);
                }
                mouseX = MousePosition.X;
            }
            if (picSlider.Left < 0)
            {
                picSlider.Left = 0;
            }
            else if (picSlider.Left > picLine.Width - picSlider.Width)
            {
                picSlider.Left = picLine.Width - picSlider.Width;
            }
            PlaybackSeconds = (int)(((double)(Parser.Songs[0].Length) / 1000) * ((double)picSlider.Left / (picLine.Width - picSlider.Width)));
            SetPlayLocation(PlaybackSeconds);
            UpdateTime();
        }

        private void picLine_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            PlaybackSeconds = (int)(((double)(Parser.Songs[0].Length) / 1000) * ((double)(e.X - (picSlider.Width / 2)) / (picLine.Width - picSlider.Width)));
            ManualTimeSelection(); 
            UpdateTime();
        }

        private void backgroundWorker2_DoWork(object sender, System.ComponentModel.DoWorkEventArgs e)
        {
            imgLink = Tools.UploadToImgur(ImageOut);
        }

        private void backgroundWorker2_RunWorkerCompleted(object sender, System.ComponentModel.RunWorkerCompletedEventArgs e)
        {
            toolTip1.SetToolTip(lblBottom, "");
            lblBottom.Cursor = Cursors.Default;
            if (!radioLocal.Checked)
            {
                Tools.DeleteFile(ImageOut);
            }
            picWorking.Visible = false;
            lblTop.Text = "";
            if (string.IsNullOrWhiteSpace(imgLink) && File.Exists(ImageOut))
            {
                lblTop.Text = "Saved successfully";
                lblBottom.Text = "Click to view";
                imgLink = ImageOut;
                lblBottom.Cursor = Cursors.Hand;
                return;
            }
            if (string.IsNullOrWhiteSpace(imgLink) && radioImgur.Checked)
            {
                lblTop.Text = "Uploading failed!";
                lblBottom.Text = "Try again later...";
                return;
            }
            lblTop.Text = "Uploaded successfully";
            lblBottom.Text = "Click to view";
            toolTip1.SetToolTip(lblBottom, "Click here to view your uploaded image");
            lblBottom.Cursor = Cursors.Hand;
            Clipboard.SetText(imgLink);
        }

        private void lblRating_Click(object sender, EventArgs e)
        {
            chkRating.Checked = !chkRating.Checked;
        }

        private double GetAudioSourcePosition()
        {
            if (BassStreams.Count == 0)
            {
                var bytes = Bass.BASS_ChannelGetPosition(BassStream);

                return bytes >= 0
                    ? Bass.BASS_ChannelBytes2Seconds(BassStream, bytes)
                    : -1.0;
            }

            double position = -1.0;

            foreach (var stream in BassStreams)
            {
                var bytes = Bass.BASS_ChannelGetPosition(stream);

                if (bytes < 0)
                    continue;

                var seconds = Bass.BASS_ChannelBytes2Seconds(
                    stream, bytes);

                if (seconds >= 0)
                {
                    position = Math.Max(position, seconds);
                }
            }

            return position;
        }

        private async void PlaybackTimer_Tick(object sender, EventArgs e)
        {            
            try
            {
                double previewStart =
                isBandFuse || isGHWTDE
                    ? 30.0
                    : Parser.Songs[0].PreviewStart / 1000.0;
                if (Bass.BASS_ChannelIsActive(BassMixer) == BASSActive.BASS_ACTIVE_PLAYING)
                {
                    // the stream is still playing...
                    var position = GetAudioSourcePosition();

                    if (position >= 0)
                    {
                        PlaybackSeconds = position;
                    }
                    SynchronizeSongVideo(PlaybackSeconds, true);
                    UpdateTime();
                    DrawSpectrum();
                    lblLyrics.Invalidate();
                    var track_vol = (float)Utils.DBToLevel(Convert.ToDouble(-1 * VolumeLevel), 1.0);
                    if (picPreview.Tag.ToString() != "preview")
                    {
                        if (!volSlide)
                        {
                            Bass.BASS_ChannelSetAttribute(BassMixer, BASSAttribute.BASS_ATTRIB_VOL, track_vol);
                        }
                        return;
                    }                                                       
                    if (PlaybackSeconds >= previewStart + FadeTime)
                    {
                        volSlide = false;
                    }
                    var previewEnd = previewStart + 30.0;
                    if (PlaybackSeconds >= (previewEnd - FadeTime) && PlaybackSeconds < previewEnd && !volSlide)                    
                    {
                        Bass.BASS_ChannelSlideAttribute(BassMixer, BASSAttribute.BASS_ATTRIB_VOL, 0, (int)(FadeTime * 1000));
                        volSlide = true;
                    }
                    if (PlaybackSeconds < previewEnd) return;
                }
                else
                {
                    PlaybackTimer.Enabled = false;                  
                }
                StopPlayback();
                PlaybackSeconds = previewStart == 0 || picPreview.Tag.ToString() == "song" ? 0 : previewStart;
                if (picLoop.Tag.ToString() != "loop") return;
                await StartPlayback().ConfigureAwait(true);                
            }
            catch (Exception)
            { }
        }
        
        private readonly Visuals Spectrum = new Visuals(); // visuals class instance
        private void DrawSpectrum()
        {
            var width = picSpect.Width;
            var height = picSpect.Height;
            var spect = Spectrum.CreateSpectrum(BassMixer, width, height, ChartGreen, ChartRed, panelPlay.BackColor, false, false, true);
            picSpect.Image = spect;
        }

        public void UpdateVolume(double volume)
        {
            if (Bass.BASS_ChannelIsActive(BassMixer) != BASSActive.BASS_ACTIVE_PAUSED &&
                Bass.BASS_ChannelIsActive(BassMixer) != BASSActive.BASS_ACTIVE_PLAYING)
            {
                return;
            }
            var track_vol = (float)Utils.DBToLevel(Convert.ToDouble(-1 * volume), 1.0);
            Bass.BASS_ChannelSetAttribute(BassMixer, BASSAttribute.BASS_ATTRIB_VOL, track_vol);
        }

        private void picVolume_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var Volume = new Volume(this, Cursor.Position);
            Volume.Show();
        }
        
        private void picPin_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            switch (picPin.Tag.ToString())
            {
                case "pinned":
                    picPin.Image = Resources.unpinned;
                    picPin.Tag = "unpinned";
                    break;
                case "unpinned":
                    picPin.Image = Resources.pinned;
                    picPin.Tag = "pinned";
                    break;
            }
            TopMost = picPin.Tag.ToString() == "pinned";
        }

        private void picVisualizer_Paint(object sender, PaintEventArgs e)
        {
            try
            {
                var g = e.Graphics;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                //always align vertically, horizontal alignment varies by field
                var stringFormat = new StringFormat
                {
                    LineAlignment = StringAlignment.Center
                };

                //draw album art
                if (RESOURCE_ALBUM_ART != null)
                {
                    g.DrawImage(RESOURCE_ALBUM_ART, picAlbumArt.Left, picAlbumArt.Top, picAlbumArt.Width, picAlbumArt.Height);
                }

                //draw user logo
                if (RESOURCE_AUTHOR_LOGO != null)
                {
                    g.DrawImage(RESOURCE_AUTHOR_LOGO, picLogo.Left, picLogo.Top, picLogo.Width, picLogo.Height);
                }
                
                //draw song name
                if (!string.IsNullOrWhiteSpace(txtSong.Text))
                {
                    stringFormat.Alignment = StringAlignment.Near;
                    using (var f = new Font(ActiveFont, (float) numFontName.Value, FontStyle.Bold))
                    {
                        g.DrawString(txtSong.Text, f, new SolidBrush(songColor), songX, songY, stringFormat);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(txtSong1.Text))
                {
                    stringFormat.Alignment = StringAlignment.Near;
                    using (var f = new Font(ActiveFont, (float) numFontName.Value, FontStyle.Bold))
                    {
                        g.DrawString(txtSong1.Text, f, new SolidBrush(songColor), songX, songY - 12, stringFormat);
                        g.DrawString(txtSong2.Text, f, new SolidBrush(songColor), songX, songY + 8, stringFormat);
                    }
                }

                //draw song time
                if (!string.IsNullOrWhiteSpace(txtTime.Text))
                {
                    //limit string to 5 characters i.e 1:23:45
                    var time = txtTime.Text.Length > 7 ? txtTime.Text.Substring(0, 6) : txtTime.Text;
                    stringFormat.Alignment = StringAlignment.Far;
                    using (var f = new Font(ActiveFont, (float) numFontTime.Value, FontStyle.Bold))
                    {
                        g.DrawString(time, f, new SolidBrush(timeColor), TimeLeft, TimeTop, stringFormat);
                    }
                }

                //draw artist name
                if (!string.IsNullOrWhiteSpace(txtArtist.Text))
                {
                    stringFormat.Alignment = StringAlignment.Near;
                    using (var f = new Font(ActiveFont, (float) numFontArtist.Value, FontStyle.Bold))
                    {
                        g.DrawString(txtArtist.Text, f, new SolidBrush(artistColor), artistX, artistY, stringFormat);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(txtArtist1.Text))
                {
                    stringFormat.Alignment = StringAlignment.Near;
                    using (var f = new Font(ActiveFont, (float)numFontArtist.Value, FontStyle.Bold))
                    {
                        g.DrawString(txtArtist1.Text, f, new SolidBrush(artistColor), artistX, artistY - 10, stringFormat);
                        g.DrawString(txtArtist2.Text, f, new SolidBrush(artistColor), artistX, artistY + 10, stringFormat);
                    }
                }

                //redraw album name
                if (!string.IsNullOrWhiteSpace(txtAlbum.Text))
                {
                    var track = "";
                    if (txtTrack.Text.Trim().Length > 0 && txtTrack.Text.Trim() != "0" && chkTrack.Checked)
                    {
                        track = " (Track #" + txtTrack.Text.Trim() + ")";
                    }
                    stringFormat.Alignment = StringAlignment.Near;
                    using (var f = new Font(ActiveFont, 11, FontStyle.Bold))
                    {
                        g.DrawString(txtAlbum.Text + track, f, new SolidBrush(albumColor), albumX, albumY, stringFormat);
                    }
                }

                var genre = "";
                var ColorforGenre = DefaultColorLight;
                if (chkGenre.Checked)
                {
                    genre = chkSubGenre.Checked && !string.IsNullOrWhiteSpace(txtSubGenre.Text) ? txtGenre.Text + " (" + txtSubGenre.Text + ")" : txtGenre.Text;
                    ColorforGenre = genreColor;
                }
                else if (chkSubGenre.Checked)
                {
                    genre = txtSubGenre.Text;
                    ColorforGenre = genreColor;
                }

                //draw genre
                if (!string.IsNullOrWhiteSpace(genre))
                {
                    stringFormat.Alignment = StringAlignment.Near;
                    using (var f = new Font(ActiveFont, 11, FontStyle.Bold))
                    {
                        g.DrawString(genre, f, new SolidBrush(ColorforGenre), genreX, genreY, stringFormat);
                    }
                }

                //draw Rating
                if (!string.IsNullOrWhiteSpace(Rating) && cboRating.Enabled)
                {
                    stringFormat.Alignment = StringAlignment.Far;
                    using (var f = new Font(ActiveFont, 11, FontStyle.Bold))
                    {
                        g.DrawString(Rating, f, new SolidBrush(RatingColor), ratingX, ratingY, stringFormat);
                    }
                }

                //draw year
                if (!string.IsNullOrWhiteSpace(txtYear.Text))
                {
                    stringFormat.Alignment = StringAlignment.Far;
                    //limit year to 4 digits, i.e 2013
                    string year;
                    string year2;
                    var year1 = txtYear.Text.Length > 4 ? txtYear.Text.Substring(0, 3) : txtYear.Text;
                    if (string.IsNullOrWhiteSpace(txtYear2.Text))
                    {
                        year = year1;
                    }
                    else if (txtYear2.Text.Length > 4)
                    {
                        year2 = txtYear2.Text.Substring(0, 3);
                        year = year1 + " (" + year2 + ")";
                    }
                    else
                    {
                        year2 = txtYear2.Text;
                        year = year1 + " (" + year2 + ")";
                    }
                    using (var f = new Font(ActiveFont, 11, FontStyle.Bold))
                    {
                        g.DrawString(year, f, new SolidBrush(yearColor), yearX, !string.IsNullOrWhiteSpace(Rating) && cboRating.Enabled ? 112f : yearY, stringFormat);
                    }
                }
                
                g.DrawImage(GetDifficultyImage(diffGuitar), diffGuitar.Left, diffGuitar.Top, diffGuitar.Width, diffGuitar.Height);
                g.DrawImage(GetDifficultyImage(diffBass), diffBass.Left, diffBass.Top, diffBass.Width, diffBass.Height);
                g.DrawImage(GetDifficultyImage(diffDrums), diffDrums.Left, diffDrums.Top, diffDrums.Width, diffDrums.Height);
                g.DrawImage(GetDifficultyImage(diffKeys), diffKeys.Left, diffKeys.Top, diffKeys.Width, diffKeys.Height);
                g.DrawImage(GetDifficultyImage(diffVocals), diffVocals.Left, diffVocals.Top, diffVocals.Width, diffVocals.Height);
                if (proGuitar.Tag.ToString() == "1")
                {
                    g.DrawImage(RESOURCE_PRO_GUITAR, proGuitar.Left, proGuitar.Top, proGuitar.Width, proGuitar.Height);
                }
                if (proBass.Tag.ToString() == "1")
                {
                    g.DrawImage(RESOURCE_PRO_BASS, proBass.Left, proBass.Top, proBass.Width, proBass.Height);
                }
                if (proKeys.Tag.ToString() == "1")
                {
                    g.DrawImage(RESOURCE_PRO_KEYS, proKeys.Left, proKeys.Top, proKeys.Width, proKeys.Height);
                }
                if (pic2x.Tag.ToString() == "1")
                {
                    g.DrawImage(RESOURCE_2X, pic2x.Left, pic2x.Top, pic2x.Width, pic2x.Height);
                }
                if (intVocals > 1)
                {
                    g.DrawImage(intVocals == 2 ? RESOURCE_HARM2 : RESOURCE_HARM3, picHarm.Left, picHarm.Top, picHarm.Width, picHarm.Height);
                }                

                //draw icons
                if (RESOURCE_ICON1 != null)
                {
                    g.DrawImage(RESOURCE_ICON1, picIcon1.Left, picIcon1.Top, picIcon1.Width, picIcon1.Height);
                }
                if (RESOURCE_ICON2 != null)
                {
                    g.DrawImage(RESOURCE_ICON2, picIcon2.Left, picIcon2.Top, picIcon2.Width, picIcon2.Height);
                }

                if (!UseOverlay || string.IsNullOrWhiteSpace(ThemeName) || RESOURCE_THEME == null) return;
                e.Graphics.DrawImage(RESOURCE_THEME, 0, 0, RESOURCE_THEME.Width, RESOURCE_THEME.Height);
            }
            catch (Exception ex)
            {
                MessageBox.Show("There was an error:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string GetRocksmithPackageAuthor(
        RocksmithPsarc archive)
        {
            try
            {
                var entry = archive.Files.FirstOrDefault(f =>
                    Path.GetFileName(f.Path).Equals(
                        "toolkit.version",
                        StringComparison.OrdinalIgnoreCase));

                if (entry == null)
                    return "Ubisoft";

                var contents = Encoding.UTF8.GetString(
                    archive.ReadFile(entry.Path));

                using (var reader = new StringReader(contents))
                {
                    string line;

                    while ((line = reader.ReadLine()) != null)
                    {
                        line = line.Trim();

                        const string prefix = "Package Author:";

                        if (line.StartsWith(prefix,
                            StringComparison.OrdinalIgnoreCase))
                        {
                            var author = line.Substring(
                                prefix.Length).Trim();

                            return author.Equals("Custom Song Creator",
                                StringComparison.OrdinalIgnoreCase)
                                ? "" : author;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Rocksmith author: " + ex.Message);
            }

            return "";
        }

        private void ControlChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
        }

        private void lblBottom_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left ||
                lblBottom.Cursor != Cursors.Hand) return;

            if (lblTop.Text == "Author:")
            {
                if (!string.IsNullOrWhiteSpace(lblBottom.Text) &&
                    !lblBottom.Text.Contains(","))
                {
                    Process.Start(
                        $"https://rhythmverse.co/songfiles/author/{lblBottom.Text.ToLowerInvariant()}");
                }
            }
            else if (!string.IsNullOrWhiteSpace(imgLink))
            {
                Process.Start(imgLink);
            }
        }

        private void picIcon1_MouseEnter(object sender, EventArgs e)
        {
            var box = (PictureBox) sender;
            var enabled = (sender == picIcon1 && RESOURCE_ICON1 != null) || (sender == picIcon2 && RESOURCE_ICON2 != null);
            toolTip1.SetToolTip(box, enabled ? "Right-click to hide the icons" : "");
            box.Cursor = enabled ? Cursors.Hand : Cursors.Default;
        }

        private void picLogo_MouseUp(object sender, MouseEventArgs e)
        {
            picLogo.Cursor = Cursors.Hand;
            if (RESOURCE_AUTHOR_LOGO != null)
            {
                picVisualizer.Invalidate();
                return;
            }
            var ofd = new OpenFileDialog
            {
                Title = "Select your logo",
                Filter = "Image Files|*.bmp;*.jpg;*.jpeg;*.png",
                InitialDirectory = Tools.CurrentFolder
            };
            ofd.ShowDialog();
            if (ofd.FileName != "" && File.Exists(ofd.FileName))
            {
                GetLogo(ofd.FileName);
            }
            picVisualizer.Invalidate();
        }

        private void picLogo_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || RESOURCE_AUTHOR_LOGO == null) return;
            mouseX = MousePosition.X;
            mouseY = MousePosition.Y;
            picLogo.Cursor = Cursors.NoMove2D;
        }

        private void txtGenre_TextChanged(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtGenre.Text))
            {
                chkGenre.Checked = true;
            }
            ControlChanged(sender, e);
        }

        private void txtSubGenre_TextChanged(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtSubGenre.Text))
            {
                chkSubGenre.Checked = true;
            }
            ControlChanged(sender, e);
        }
        
        private void txtTime_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTime.Text)) return;
            try
            {
                Convert.ToDateTime(txtTime.Text);
            }
            catch (Exception)
            {
                MessageBox.Show("That's not a valid duration value", "Visualizer", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                txtTime.Text = "";
                txtTime.Focus();
            }
        }

        private void toolStripClearIcon_Click(object sender, EventArgs e)
        {
            RESOURCE_ICON1 = null;
            RESOURCE_ICON2 = null;
            picVisualizer.Invalidate();
        }

        private bool IsFortniteFolder(string folder)
        {
            if (File.Exists(Path.Combine(folder, "song.fnf")))
                return true;

            var ini = Path.Combine(folder, "song.ini");

            if (!File.Exists(ini))
                return false;

            return File.ReadLines(ini).Any(line =>
            {
                var parts = line.Split(new[] { '=' }, 2);

                return parts.Length == 2 &&
                       parts[0].Trim().Equals(
                           "game_origin",
                           StringComparison.OrdinalIgnoreCase) &&
                       parts[1].Trim().Trim('"').Equals(
                           "fnfestival",
                           StringComparison.OrdinalIgnoreCase);
            });
        }

        private bool PrepMixerCH(bool ignorePlaybackInstruments)
        {
            BassStreams.Clear();
            try
            {
                InitBass();
                var audioFiles = isOpus ? opusFiles :
                 isMP3 ? mp3Files :
                 isWAV ? wavFiles :
                 isBandFuse ? cltFiles :
                 oggFiles;

                var audioFile = audioFiles[0];
                if (isOpus)
                {
                    BassStream = BassOpus.BASS_OPUS_StreamCreateFile(audioFile, 0L, 0L, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_SAMPLE_FLOAT);
                }
                else if (isBandFuse && cltFiles.Any())
                {
                    BassStream = CreateBandFuseStream(audioFile);
                }
                else //ogg and wav and mp3
                {
                    BassStream = Bass.BASS_StreamCreateFile(audioFile, 0L, 0L, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_SAMPLE_FLOAT);
                }

                // create a decoder for the audio file(s)
                var channel_info = Bass.BASS_ChannelGetInfo(BassStream);

                if (channel_info == null || channel_info.chans == 0)
                {
                    throw new InvalidOperationException(
                        "Unable to retrieve audio channel information: " +
                        Bass.BASS_ErrorGetCode());
                }

                // The initial decoder was only needed for channel information.
                Bass.BASS_StreamFree(BassStream);
                BassStream = 0;

                // Create the stereo output mixer.
                var mixerFlags = BASSFlag.BASS_SAMPLE_FLOAT |
                 BASSFlag.BASS_MIXER_END;

                if ((isFNF && exportFNFAudio.Checked) ||
                    (isBandFuse && exportBandFuseAudio.Checked) ||
                    (isGHWTDE && exportGHWTDEAudio.Checked))
                {
                    mixerFlags |= BASSFlag.BASS_STREAM_DECODE;
                }

                BassMixer = BassMix.BASS_Mixer_StreamCreate(
                    channel_info.freq, 2, mixerFlags);

                if (BassMixer == 0)
                {
                    throw new InvalidOperationException(
                        "Error creating audio mixer: " +
                        Bass.BASS_ErrorGetCode());
                }

                var folder = Path.GetDirectoryName(audioFile) + "\\";
                var ext = isOpus ? "opus" : (isMP3 ? "mp3" : (isWAV ? "wav" : (isBandFuse ? "clt" : "ogg")));
                var drums = folder + "drums." + ext;
                var drums1 = folder + "drums_1." + ext;
                var drums2 = folder + "drums_2." + ext;
                var drums3 = folder + "drums_3." + ext;
                var drums4 = folder + "drums_4." + ext;
                var bass = folder + "bass." + ext;
                var rhythm = folder + "rhythm." + ext;
                var guitar = folder + "guitar." + ext;
                var guitar1 = folder + "guitar_1." + ext;
                var guitar2 = folder + "guitar_2." + ext;
                var keys = folder + "keys." + ext;
                if (!File.Exists(keys))
                {
                    keys = folder + "keyboard." + ext;
                }
                var vocals = folder + "vocals." + ext;
                var vocals1 = folder + "vocals_1." + ext;
                var vocals2 = folder + "vocals_2." + ext;
                var backing = folder + "backing." + ext;
                var song = folder + "song." + ext;
                var crowd = folder + "crowd." + ext;

                if (File.Exists(drums) || File.Exists(drums1) || File.Exists(drums2) || File.Exists(drums3) || File.Exists(drums4))
                {
                    Parser.Songs[0].ChannelsDrums = 2; //don't matter as long as it's more than 0 to enable it
                    Parser.Songs[0].ChannelsDrumsStart = 0;
                }
                if (File.Exists(bass) || File.Exists(rhythm))
                {
                    Parser.Songs[0].ChannelsBass = 2;
                    Parser.Songs[0].ChannelsBassStart = 2;
                }
                if (isBandFuse)
                {
                    Parser.Songs[0].ChannelsGuitar =
                        File.Exists(guitar1) ? 2 : 0;

                    Parser.Songs[0].ChannelsKeys =
                        File.Exists(guitar2) ? 2 : 0;
                }
                else
                {
                    if (File.Exists(guitar) ||
                        File.Exists(guitar1) ||
                        File.Exists(guitar2))
                    {
                        Parser.Songs[0].ChannelsGuitar = 2;
                        Parser.Songs[0].ChannelsGuitarStart = 4;
                    }

                    if (File.Exists(keys))
                    {
                        Parser.Songs[0].ChannelsKeys = 2;
                    }
                }
                if (File.Exists(vocals) || File.Exists(vocals1) || File.Exists(vocals2))
                {
                    Parser.Songs[0].ChannelsVocals = 2;
                    Parser.Songs[0].ChannelsVocalsStart = 6;
                    Parser.Songs[0].ChannelsTotal = channel_info.chans;
                }
                if (File.Exists(crowd))
                {
                    Parser.Songs[0].ChannelsCrowd = 2;
                }

                if (!ignorePlaybackInstruments)
                {
                    updatePlaybackInstruments();
                }                              

                Parser.Songs[0].OriginalAttenuationValues = "";
                Parser.Songs[0].AttenuationValues = "";
                Parser.Songs[0].PanningValues = "";
                
                if (PlayDrums)
                {
                    if (File.Exists(drums))
                    {
                        AddAudioToMixer(drums);
                    }
                    else
                    {
                        var split_drums = new List<string> { drums1, drums2, drums3, drums4 };
                        foreach (var drum in split_drums.Where(File.Exists))
                        {
                            AddAudioToMixer(drum);
                        }
                    }
                }
                if (PlayBass)
                {                    
                    if (File.Exists(bass))
                    {
                        AddAudioToMixer(bass);
                    }
                    else if (File.Exists(rhythm))
                    {
                        AddAudioToMixer(rhythm);
                    }
                }
                if (isBandFuse)
                {
                    if (PlayGuitar && File.Exists(guitar1))
                    {
                        AddAudioToMixer(guitar1);
                    }

                    if (PlayKeys && File.Exists(guitar2))
                    {
                        AddAudioToMixer(guitar2);
                    }
                }
                else
                {
                    if (PlayGuitar && audioFiles.Length > 1)
                    {
                        if (File.Exists(guitar))
                        {
                            AddAudioToMixer(guitar);
                        }
                        else
                        {
                            foreach (var gtr in new[] { guitar1, guitar2 }
                                .Where(File.Exists))
                            {
                                AddAudioToMixer(gtr);
                            }
                        }
                    }

                    if (PlayKeys && File.Exists(keys))
                    {
                        AddAudioToMixer(keys);
                    }
                }
                if (PlayVocals)
                {
                    if (File.Exists(vocals))
                    {
                        AddAudioToMixer(vocals);
                    }
                    else
                    {
                        var split_vocals = new List<string> { vocals1, vocals2 };
                        foreach (var vocal in split_vocals.Where(File.Exists))
                        {
                            AddAudioToMixer(vocal);
                        }
                    }
                }
                if (PlayBacking)
                {
                    if (File.Exists(backing))
                    {
                        AddAudioToMixer(backing);
                    }
                    else if (File.Exists(song))
                    {
                        AddAudioToMixer(song);
                    }
                    else if (audioFiles.Length == 1 && audioFile.Equals(guitar, StringComparison.OrdinalIgnoreCase))
                    {
                        AddAudioToMixer(guitar);
                    }
                }
                if (PlayCrowd && File.Exists(crowd))
                {
                    AddAudioToMixer(crowd);
                }
            }
            catch (Exception ex)
            {
                var error = $"Error preparing CH mixer\nError:\n{ex.Message}\nStack Trace:\n{ex.StackTrace}";
                Clipboard.SetText(error);
                MessageBox.Show(error, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            lblSongLength.Text = Parser.GetSongDuration(Parser.Songs[0].Length.ToString(CultureInfo.InvariantCulture));
            txtTime.Text = lblSongLength.Text;
            return BassMixer != 0 && BassStreams.Count > 0;
        }

        private void AddAudioToMixer(string audioFile)
        {
            if (!File.Exists(audioFile))
                return;

            var flags = BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_SAMPLE_FLOAT;

            int stream;

            if (isBandFuse)
            {
                stream = CreateBandFuseStream(audioFile);
            }
            else if (isOpus)
            {
                stream = BassOpus.BASS_OPUS_StreamCreateFile(audioFile, 0L, 0L, flags);
            }
            else
            {
                stream = Bass.BASS_StreamCreateFile(audioFile, 0L, 0L, flags);
            }

            if (stream == 0)
            {
                throw new InvalidOperationException(
                    "Error creating stream: " + audioFile +
                    "\n" + Bass.BASS_ErrorGetCode());
            }

            var streamInfo = Bass.BASS_ChannelGetInfo(stream);

            if (streamInfo == null || streamInfo.chans == 0)
            {
                Bass.BASS_StreamFree(stream);

                throw new InvalidOperationException("Invalid audio channel information: " + audioFile);
            }

            if (!BassMix.BASS_Mixer_StreamAddChannel(
                BassMixer, stream, BASSFlag.BASS_MIXER_MATRIX))
            {
                var error = Bass.BASS_ErrorGetCode();
                Bass.BASS_StreamFree(stream);

                throw new InvalidOperationException("Error adding stream to mixer: " + error);
            }

            BassStreams.Add(stream);
            BassStream = stream;

            long length = Bass.BASS_ChannelGetLength(stream);

            if (length >= 0)
            {
                double seconds = Bass.BASS_ChannelBytes2Seconds(stream, length);

                Parser.Songs[0].Length = Math.Max(
                    Parser.Songs[0].Length,
                    (int)(seconds * 1000));
            }
        }

        private static string ResolveRocksmithArchive(string path)
        {
            if (path.EndsWith("_m.psarc",
                StringComparison.OrdinalIgnoreCase))
            {
                var pcPath =
                    path.Substring(0, path.Length - 8) +
                    "_p.psarc";

                if (File.Exists(pcPath))
                {
                    return pcPath;
                }
            }

            return path;
        }

        private static SongData PrepareRocksmithAssets(
            RocksmithPsarc archive,
            bool isRS1,
            string workspace)
        {
            // Metadata
            var manifest = isRS1
                ? archive.Files.FirstOrDefault(f =>
                    f.Path.EndsWith(
                        "songs.manifest.json",
                        StringComparison.OrdinalIgnoreCase))
                  ?? archive.Files.FirstOrDefault(f =>
                    f.Path.EndsWith(
                        ".json",
                        StringComparison.OrdinalIgnoreCase))
                : archive.Files.FirstOrDefault(f =>
                    f.Path.EndsWith(
                        ".hsan",
                        StringComparison.OrdinalIgnoreCase));

            if (manifest == null)
            {
                throw new InvalidDataException(
                    "Rocksmith metadata not found.");
            }

            var json = Encoding.UTF8.GetString(
                archive.ReadFile(manifest.Path));

            SongData song;

            bool success = isRS1
                ? ReadRS1Manifest(json, out song)
                : ReadHSAN(json, out song);

            if (!success || song == null)
            {
                throw new InvalidDataException(
                    "Unable to read Rocksmith metadata.");
            }

            song.ChartAuthor = GetRocksmithPackageAuthor(archive);

            song.PreviewStart = 30000;

            if (isRS1)
            {
                var length =
                    RocksmithConverter2012.GetSongLengthMs(archive);

                if (length > 0)
                {
                    song.Length = length;
                }
            }

            // Extract full-length audio.
            var extension = isRS1 ? ".ogg" : ".wem";

            var audio = archive.Files
                .Where(f => f.Path.EndsWith(
                    extension, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(f => f.Length)
                .FirstOrDefault();

            if (audio == null)
            {
                throw new InvalidDataException(
                    "Rocksmith audio not found.");
            }

            var outputAudio = Path.Combine(
                workspace, "backing.wem");

            archive.ExtractFile(audio.Path, outputAudio);

            if (!File.Exists(outputAudio) ||
                new FileInfo(outputAudio).Length == 0)
            {
                throw new InvalidDataException(
                    "Rocksmith audio extraction failed.");
            }

            // Optional vocal MIDI.
            try
            {
                var midi = Path.Combine(workspace, "notes.mid");

                bool converted = isRS1
                    ? RocksmithConverter2012.ConvertToMidi(archive, midi)
                    : RocksmithConverter2014.ConvertToMidi(archive, midi);

                if (!converted || !HasMidiHeader(midi))
                {
                    if (File.Exists(midi))
                    {
                        File.Delete(midi);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Rocksmith MIDI: " + ex.Message);
            }

            // Optional artwork.
            try
            {
                var artFolder = isRS1
                    ? "GRAssets/AlbumArt/"
                    : "gfxassets/album_art/";

                var artwork = archive.Files
                    .Where(f =>
                        f.Path.StartsWith(
                            artFolder,
                            StringComparison.OrdinalIgnoreCase) &&
                        f.Path.EndsWith(
                            ".dds",
                            StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(f => f.Length)
                    .FirstOrDefault();

                if (artwork != null)
                {
                    GameTexture.ConvertDdsToPng(
                        archive.ReadFile(artwork.Path),
                        Path.Combine(workspace, "cover.png"));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "Rocksmith artwork: " + ex.Message);
            }

            return song;
        }

        private static bool ReadRS1Manifest(string json, out SongData result)
        {
            result = null;
            try
            {
                var manifest = JObject.Parse(json);
                var entries = manifest["Entries"] as JObject;

                if (entries == null)
                    return false;

                var arrangements = entries.Properties()
                    .Select(p => p.Value["Attributes"] as JObject)
                    .Where(a => a != null)
                    .ToList();

                if (arrangements.Count == 0)
                    return false;

                // Prefer a representative instrumental arrangement.
                var attributes = arrangements.FirstOrDefault(a =>
                    a.Value<bool?>("RepresentativeArrangement") == true &&
                    !string.Equals(a.Value<string>("ArrangementName"),
                        "Vocals", StringComparison.OrdinalIgnoreCase))

                    ?? arrangements.FirstOrDefault(a =>
                        !string.Equals(a.Value<string>("ArrangementName"),
                            "Vocals", StringComparison.OrdinalIgnoreCase))

                    ?? arrangements[0];

                var song = new SongData();
                song.Initialize();

                song.Name = attributes.Value<string>("SongName") ?? "";
                song.Artist = attributes.Value<string>("ArtistName") ?? "";
                song.Album = attributes.Value<string>("AlbumName") ?? "";
                song.ShortName = attributes.Value<string>("SongKey") ?? "";
                song.YearReleased = attributes.Value<int?>("SongYear") ?? 0;

                string genre = attributes.Value<string>("Genre") ?? "";

                song.Genre = genre.StartsWith("PLACEHOLDER",
                    StringComparison.OrdinalIgnoreCase) ? "" : genre;

                song.VocalParts = arrangements.Any(a =>
                    string.Equals(a.Value<string>("ArrangementName"),
                        "Vocals", StringComparison.OrdinalIgnoreCase)) ? 1 : 0;

                if (string.IsNullOrWhiteSpace(song.Name) ||
                    string.IsNullOrWhiteSpace(song.Artist))
                {
                    return false;
                }

                foreach (var arrangement in arrangements)
                {
                    var instrument = (arrangement.Value<string>(
                        "ArrangementName") ?? "")
                        .ToLowerInvariant()
                        .Replace(" ", "");

                    var rawDifficulty =
                        arrangement.Value<double?>("SongDifficulty") ?? 0;

                    var difficulty = (int)Math.Max(1,
                        Math.Min(7, Math.Ceiling(rawDifficulty / 2.0)));

                    switch (instrument)
                    {
                        case "lead":
                        case "combo":
                        case "singlenote":
                        case "guitar":
                            song.GuitarDiff = Math.Max(
                                song.GuitarDiff, difficulty);
                            break;

                        case "rhythm":
                        case "chord":
                            song.RhythmDiff = Math.Max(
                                song.RhythmDiff, difficulty);
                            break;

                        case "bass":
                            song.BassDiff = Math.Max(
                                song.BassDiff, difficulty);
                            break;

                        case "vocals":
                            song.VocalsDiff = 1;
                            break;
                    }
                }

                result = song;

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Rocksmith 2012 manifest: " + ex);
                return false;
            }
        }

        public static bool ReadHSAN(string json, out SongData result)
        {
            result = null;

            try
            {
                var root = JObject.Parse(json);
                var entries = root["Entries"] as JObject;

                if (entries == null)
                    return false;

                var arrangements = entries.Properties()
                    .Select(p => p.Value["Attributes"] as JObject)
                    .Where(a => a != null)
                    .ToList();

                // Find an arrangement containing complete song metadata.
                var metadata = arrangements
                    .Where(a => a["SongName"] != null &&
                                a["ArtistName"] != null)
                    .OrderByDescending(a =>
                        a.Value<int?>("Representative") ?? 0)
                    .FirstOrDefault();

                if (metadata == null)
                    return false;

                var song = new SongData();
                song.Initialize();

                song.ChartAuthor = "Rocksmith 2014";
                song.Name = metadata.Value<string>("SongName") ?? "";
                song.Artist = metadata.Value<string>("ArtistName") ?? "";
                song.Album = metadata.Value<string>("AlbumName") ?? "";
                song.InternalName = metadata.Value<string>("SongKey") ?? "";

                song.YearReleased =
                    metadata.Value<int?>("SongYear") ?? 0;

                song.Length = Convert.ToInt32(
                    (metadata.Value<double?>("SongLength") ?? 0)
                    * 1000.0);

                // Prefer representative arrangements over alternate ones.
                foreach (var arrangement in arrangements
                    .OrderBy(a => a.Value<int?>("Representative") ?? 0))
                {
                    var instrument =
                        arrangement.Value<string>("ArrangementName") ?? "";

                    var difficulty = GetRocksmithDifficulty(arrangement);

                    switch (instrument.ToLowerInvariant())
                    {
                        case "lead":
                            song.GuitarDiff = difficulty;
                            break;

                        case "rhythm":
                            song.RhythmDiff = difficulty;
                            break;

                        case "bass":
                            song.BassDiff = difficulty;
                            break;

                        case "vocals":
                        case "jvocals":
                            song.VocalsDiff = 1;
                            break;
                    }
                }

                result = song;
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error parsing HSAN: " + ex.Message);
                return false;
            }
        }

        private async Task ExtractPsArc(string file)
        {
            await loadDefaults().ConfigureAwait(true);

            picWorking.Visible = true;

            try
            {
                var workspace =
                    CreateSongWorkSubfolder("rocksmith");

                bool isRS1 = Path.GetExtension(file).Equals(
                    ".dat", StringComparison.OrdinalIgnoreCase);

                var timer = Stopwatch.StartNew();

                var song = await Task.Run(() =>
                {
                    if (isRS1)
                    {
                        var decrypted = Path.Combine(
                            workspace, "decrypted.psarc");

                        if (!RocksmithConverter2012.TryDecryptDATFile(
                            file, decrypted))
                        {
                            throw new InvalidDataException(
                                "Unable to decrypt Rocksmith DAT.");
                        }

                        using (var outer =
                            new RocksmithPsarc(decrypted))
                        using (var archive =
                            OpenRS1SongArchive(outer))
                        {
                            return PrepareRocksmithAssets(
                                archive, true, workspace);
                        }
                    }

                    using (var archive = new RocksmithPsarc(
                        ResolveRocksmithArchive(file)))
                    {
                        return PrepareRocksmithAssets(
                            archive, false, workspace);
                    }

                }).ConfigureAwait(true);

                Debug.WriteLine(
                    "Rocksmith preparation: " +
                    timer.ElapsedMilliseconds + " ms");

                Parser.Songs = new List<SongData> { song };

                // Validate audio and determine its actual duration.
                rsAudioFile = Path.Combine(
                    workspace, "backing.wem");

                InitBass();

                var stream = BASS_VGMSTREAM_StreamCreate(
                    rsAudioFile,
                    BASSFlag.BASS_STREAM_DECODE |
                    BASSFlag.BASS_SAMPLE_FLOAT);

                if (stream == 0)
                {
                    throw new InvalidDataException(
                        "Unable to open Rocksmith audio: " +
                        Bass.BASS_ErrorGetCode());
                }

                try
                {
                    var bytes = Bass.BASS_ChannelGetLength(stream);

                    if (bytes > 0)
                    {
                        song.Length = (int)Math.Round(
                            Bass.BASS_ChannelBytes2Seconds(
                                stream, bytes) * 1000.0);
                    }
                }
                finally
                {
                    Bass.BASS_StreamFree(stream);
                }

                // Preserve known pro instrument metadata.
                song.ProGuitarDiff = Math.Max(
                    song.GuitarDiff, song.RhythmDiff);

                song.ProBassDiff = song.BassDiff;

                // Optional synchronized vocals.
                var midi = Path.Combine(workspace, "notes.mid");

                bool hasLyrics = false;

                if (HasMidiHeader(midi))
                {
                    try
                    {
                        MIDITools.Initialize(true);

                        if (MIDITools.ReadMIDIFile(midi, 170, true))
                        {
                            song.BPM = MIDITools.MIDIInfo.AverageBPM;

                            hasLyrics =
                                MIDITools.LyricsVocals.Lyrics.Any() &&
                                MIDITools.PhrasesVocals.Phrases.Any();
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(
                            "Rocksmith lyrics: " + ex.Message);

                        MIDITools.Initialize(true);
                    }
                }

                if (hasLyrics)
                {
                    song.VocalsDiff = 1;
                    song.VocalParts = 1;
                }

                isWEM = true;

                loadDTA();

                lblLyrics.Visible = hasLyrics;

                // Artwork
                var art = Path.Combine(workspace, "cover.png");

                if (File.Exists(art))
                {
                    getImage(art);
                }

                Height = maxHeight;
                picPlayPause.Cursor = Cursors.Hand;
                picStop.Cursor = Cursors.Hand;

                if (picAutoPlay.Tag.ToString() == "autoplay")
                {
                    await StartPlayback().ConfigureAwait(true);
                }
            }
            catch
            {
                StopPlayback();

                ClearSongWorkFolder();

                rsAudioFile = null;
                isWEM = false;

                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;

                throw;
            }
            finally
            {
                picWorking.Visible = false;
            }
        }

        private static RocksmithPsarc OpenRS1SongArchive(RocksmithPsarc outer)
        {
            var entry = outer.Files
                .Where(f => f.Path.EndsWith(".psarc",
                    StringComparison.OrdinalIgnoreCase))
                .Where(f => !Path.GetFileName(f.Path)
                    .StartsWith("DLC_Tone_",
                        StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(f => f.Length)
                .FirstOrDefault();

            if (entry == null)
                throw new InvalidDataException(
                    "No Rocksmith song archive found.");

            return new RocksmithPsarc(outer.ReadFile(entry.Path));
        }

        private bool ReadRS1Manifest(string json)
        {
            try
            {
                var manifest = JObject.Parse(json);
                var entries = manifest["Entries"] as JObject;

                if (entries == null)
                    return false;

                var arrangements = entries.Properties()
                    .Select(p => p.Value["Attributes"] as JObject)
                    .Where(a => a != null)
                    .ToList();

                if (arrangements.Count == 0)
                    return false;

                // Prefer a representative instrumental arrangement.
                var attributes = arrangements.FirstOrDefault(a =>
                    a.Value<bool?>("RepresentativeArrangement") == true &&
                    !string.Equals(a.Value<string>("ArrangementName"),
                        "Vocals", StringComparison.OrdinalIgnoreCase))

                    ?? arrangements.FirstOrDefault(a =>
                        !string.Equals(a.Value<string>("ArrangementName"),
                            "Vocals", StringComparison.OrdinalIgnoreCase))

                    ?? arrangements[0];

                var song = new SongData();
                song.Initialize();

                song.Name = attributes.Value<string>("SongName") ?? "";
                song.Artist = attributes.Value<string>("ArtistName") ?? "";
                song.Album = attributes.Value<string>("AlbumName") ?? "";
                song.ShortName = attributes.Value<string>("SongKey") ?? "";
                song.YearReleased = attributes.Value<int?>("SongYear") ?? 0;

                string genre = attributes.Value<string>("Genre") ?? "";

                song.Genre = genre.StartsWith("PLACEHOLDER",
                    StringComparison.OrdinalIgnoreCase) ? "" : genre;

                song.VocalParts = arrangements.Any(a =>
                    string.Equals(a.Value<string>("ArrangementName"),
                        "Vocals", StringComparison.OrdinalIgnoreCase)) ? 1 : 0;

                if (string.IsNullOrWhiteSpace(song.Name) ||
                    string.IsNullOrWhiteSpace(song.Artist))
                {
                    return false;
                }

                Parser.Songs = new List<SongData> { song };

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Rocksmith 2012 manifest: " + ex);
                return false;
            }
        }

        private static short GetRocksmithDifficulty(JObject arrangement)
        {
            double difficulty =
                arrangement.Value<double?>("SongDifficulty") ?? 0;

            return (short)Math.Max(1,
                Math.Min(7, Math.Ceiling(difficulty * 7)));
        }

        public bool ReadHSAN(string json)
        {
            Parser.Songs = new List<SongData>();

            try
            {
                var root = JObject.Parse(json);
                var entries = root["Entries"] as JObject;

                if (entries == null)
                    return false;

                var arrangements = entries.Properties()
                    .Select(p => p.Value["Attributes"] as JObject)
                    .Where(a => a != null)
                    .ToList();

                // Find an arrangement containing complete song metadata.
                var metadata = arrangements
                    .Where(a => a["SongName"] != null &&
                                a["ArtistName"] != null)
                    .OrderByDescending(a =>
                        a.Value<int?>("Representative") ?? 0)
                    .FirstOrDefault();

                if (metadata == null)
                    return false;

                var song = new SongData();
                song.Initialize();

                song.ChartAuthor = "Rocksmith 2014";
                song.Name = metadata.Value<string>("SongName") ?? "";
                song.Artist = metadata.Value<string>("ArtistName") ?? "";
                song.Album = metadata.Value<string>("AlbumName") ?? "";
                song.InternalName = metadata.Value<string>("SongKey") ?? "";

                song.YearReleased =
                    metadata.Value<int?>("SongYear") ?? 0;

                song.Length = Convert.ToInt32(
                    (metadata.Value<double?>("SongLength") ?? 0)
                    * 1000.0);

                // Prefer representative arrangements over alternate ones.
                foreach (var arrangement in arrangements
                    .OrderBy(a => a.Value<int?>("Representative") ?? 0))
                {
                    var instrument =
                        arrangement.Value<string>("ArrangementName") ?? "";

                    var difficulty = GetRocksmithDifficulty(arrangement);

                    switch (instrument.ToLowerInvariant())
                    {
                        case "lead":
                            song.GuitarDiff = difficulty;
                            break;

                        case "rhythm":
                            song.RhythmDiff = difficulty;
                            break;

                        case "bass":
                            song.BassDiff = difficulty;
                            break;

                        case "vocals":
                        case "jvocals":
                            song.VocalsDiff = 1;
                            break;
                    }
                }

                Parser.Songs.Add(song);
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error parsing HSAN: " + ex.Message);
                return false;
            }
        }

        string rsAudioFile;

        private async Task PlayARCFolder(string albumArt, string midiFile, string audioFile)
        {
            if (File.Exists(albumArt))
            {
                getImage(albumArt);
            }
            loadDTA();
            try
            {
                if (MIDITools.LyricsVocals.Lyrics.Any() || MIDITools.PhrasesVocals.Phrases.Any())
                {
                    lblLyrics.Visible = true;
                }
                else
                {
                    lblLyrics.Visible = false;
                }
            }
            catch
            {
                lblLyrics.Visible = false;
            }
            isMP3 = false;
            isOpus = false;
            isWAV = false;
            isOgg = false;
            isFortniteMultichannel = false;
            isWEM = true;
            Height = maxHeight;
            picPlayPause.Cursor = Cursors.Hand;
            picStop.Cursor = Cursors.Hand;
            PlaybackSeconds = picPreview.Tag.ToString() == "preview" ? 30.0 : 0.0;
            rsAudioFile = audioFile;
            await StartPlayback().ConfigureAwait(true);           
        }

        private async Task ExtractSNG(string file)
        {
            await loadDefaults().ConfigureAwait(true);

            var outFolder = CreateSongWorkSubfolder("extracted");

            var success = await Tools.ExtractSNG(file, outFolder)
                .ConfigureAwait(true);

            if (!success ||
                (!File.Exists(Path.Combine(outFolder, "song.ini")) &&
                 !File.Exists(Path.Combine(outFolder, "song.fnf"))))
            {
                ClearSongWorkFolder();
                return;
            }

            await PlayCHFolder(outFolder, false)
                .ConfigureAwait(true);
        }

        private void PrepareSongVideo(string folder)
        {
            _songVideoPath = null;

            try
            {
                var song = Parser.Songs.FirstOrDefault();

                // Respect the explicit video tag.
                if (song != null &&
                    !string.IsNullOrWhiteSpace(song.VideoFile))
                {
                    var path = Path.Combine(folder, song.VideoFile);

                    if (File.Exists(path))
                    {
                        _songVideoPath = path;
                        return;
                    }
                }

                // Fall back to conventional filenames.
                var preferredNames = new[]
                {
            "video.mp4",
            "video.webm",
            "background.avi",
            "background.mp4",
            "bg.mp4",
            "bg.webm"
        };

                foreach (var name in preferredNames)
                {
                    var path = Path.Combine(folder, name);

                    if (File.Exists(path))
                    {
                        _songVideoPath = path;
                        return;
                    }
                }

                // Finally, look for other video filenames.
                _songVideoPath = Directory.EnumerateFiles(folder)
                    .FirstOrDefault(file =>
                    {
                        var extension = Path.GetExtension(file)
                            .ToLowerInvariant();

                        return (extension == ".mp4" ||
                                extension == ".webm" ||
                                extension == ".avi" ||
                                extension == ".mkv") &&
                               !Path.GetFileNameWithoutExtension(file)
                                   .Equals("preview",
                                       StringComparison.OrdinalIgnoreCase);
                    });
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error locating video: " + ex);
            }
        }

        private static string[] FindLooseAudioFiles(string folder)
        {
            foreach (var extension in new[]
            {
        "*.opus", "*.mp3", "*.wav", "*.ogg"
    })
            {
                var files = Directory.GetFiles(
                    folder, extension, SearchOption.TopDirectoryOnly)
                    .Where(f => !Path.GetFileNameWithoutExtension(f)
                        .Equals("preview",
                            StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (files.Length > 0)
                {
                    return files;
                }
            }

            return Array.Empty<string>();
        }

        private void ConfigureLooseAudioFiles(string[] files)
        {
            if (files == null || files.Length == 0)
            {
                throw new InvalidDataException(
                    "No supported audio files found.");
            }

            var extension = Path.GetExtension(files[0])
                .ToLowerInvariant();

            isOpus = extension == ".opus";
            isOgg = extension == ".ogg";
            isMP3 = extension == ".mp3";
            isWAV = extension == ".wav";

            opusFiles = isOpus ? files : Array.Empty<string>();
            oggFiles = isOgg ? files : Array.Empty<string>();
            mp3Files = isMP3 ? files : Array.Empty<string>();
            wavFiles = isWAV ? files : Array.Empty<string>();
        }

        private async Task PlayCHFolder(
        string outFolder, bool resetSong = true)
        {
            if (IsFortniteFolder(outFolder))
            {
                await PlayFNFFolder(outFolder, resetSong)
                    .ConfigureAwait(true);

                return;
            }

            if (resetSong)
            {
                await loadDefaults().ConfigureAwait(true);
            }

            var ini = Path.Combine(outFolder, "song.ini");

            if (!File.Exists(ini) ||
                !Parser.ReadINIFile(ini) ||
                !Parser.Songs.Any())
            {
                MessageBox.Show(
                    "Could not read song.ini",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Exclamation);

                return;
            }

            loadDTA();

            var song = Parser.Songs[0];

            // Album artwork
            var art = new[]
            {
                Path.Combine(outFolder, "album.png"),
                Path.Combine(outFolder, "album.jpg"),
                Path.Combine(outFolder, "album.jpeg")
            }.FirstOrDefault(File.Exists);

            if (!string.IsNullOrEmpty(art))
            {
                getImage(art);
            }

            // Discover chart files
            var midi = Path.Combine(outFolder, "notes.mid");

            var chart = Path.Combine(outFolder, "notes.chart");

            if (!File.Exists(chart))
            {
                chart = Directory.GetFiles(
                    outFolder, "*.chart",
                    SearchOption.TopDirectoryOnly)
                    .FirstOrDefault();
            }

            if (!HasMidiHeader(midi) &&
                !string.IsNullOrWhiteSpace(song.ShortName) &&
                song.ShortName.IndexOfAny(
                    Path.GetInvalidFileNameChars()) < 0)
            {
                midi = Path.Combine(
                    outFolder, song.ShortName + ".mid");
            }

            try
            {
                if (!string.IsNullOrEmpty(chart) &&
                    (song.IsSoundSystem || !HasMidiHeader(midi)))
                {
                    var converted =
                        ChartToRockBandMidi.ConvertChartToMidi(
                            chart, song.IsSoundSystem);

                    var output = Path.Combine(
                        GetSongWorkFolder(), "notes.mid");

                    NAudio.Midi.MidiFile.Export(output, converted);

                    if (HasMidiHeader(output))
                    {
                        midi = output;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Chart conversion: " + ex.Message);
            }

            ReadOptionalRockBandMidi(midi);

            ConfigureLooseAudioFiles(FindLooseAudioFiles(outFolder));

            PrepareSongVideo(outFolder);

            Height = maxHeight;
            picPlayPause.Cursor = Cursors.Hand;
            picStop.Cursor = Cursors.Hand;

            await StartPlayback().ConfigureAwait(true);
        }

        private long GetVideoTime(double audioSeconds)
        {
            if (Parser.Songs == null || !Parser.Songs.Any())
                return 0;

            var song = Parser.Songs[0];

            return (long)Math.Round(
                audioSeconds * 1000.0
                - BassBuffer
                + song.VideoStartTime
                - song.AudioOffset);
        }

        private void ShowSongVideo(bool visible)
        {
            videoView.Visible = visible;
            picLastFM.Visible = !visible;

            if (visible)
            {
                videoView.BringToFront();
            }
        }

        private void SynchronizeSongVideo(
    double audioSeconds,
    bool play,
    bool force = false)
        {
            if (_videoClosing ||
                !autoplayMusicVideos.Checked ||
                string.IsNullOrEmpty(_songVideoPath))
            {
                return;
            }

            if (!force)
            {
                if (_videoSyncClock.ElapsedMilliseconds <
                        VideoSyncInterval ||
                    !_vlcQueue.IsCompleted)
                {
                    return;
                }
            }

            _videoSyncClock.Restart();

            var path = _songVideoPath;
            var targetTime = GetVideoTime(audioSeconds);

            int requestVersion = Interlocked.Increment(
                ref _videoRequestVersion);

            ShowSongVideo(targetTime >= 0);

            _ = QueueVlcOperation(() =>
            {
                // Ignore outdated seek requests.
                if (requestVersion !=
                    Volatile.Read(ref _videoRequestVersion))
                {
                    return;
                }

                // The video has not reached its start time yet.
                if (targetTime < 0)
                {
                    if (_mediaPlayer.IsPlaying)
                    {
                        _mediaPlayer.SetPause(true);
                    }

                    return;
                }

                // Load the media only when needed.
                if (_currentVlcMedia == null)
                {
                    _currentVlcMedia = new Media(
                        _libVLC,
                        path,
                        FromType.FromPath,
                        "input-repeat=1000");

                    _mediaPlayer.Media = _currentVlcMedia;
                }

                if (play)
                {
                    if (_mediaPlayer.State == VLCState.Paused)
                    {
                        _mediaPlayer.SetPause(false);
                    }
                    else if (!_mediaPlayer.IsPlaying &&
                             _mediaPlayer.State != VLCState.Opening &&
                             _mediaPlayer.State != VLCState.Buffering)
                    {
                        _mediaPlayer.Play();
                    }
                }
                else if (_mediaPlayer.IsPlaying)
                {
                    _mediaPlayer.SetPause(true);
                }

                if (!_mediaPlayer.IsSeekable)
                    return;

                var position = targetTime;
                var duration = _mediaPlayer.Length;

                if (duration > 0)
                {
                    position %= duration;
                }

                long difference = Math.Abs(
                    position - _mediaPlayer.Time);

                if (duration > 0)
                {
                    difference %= duration;
                    difference = Math.Min(
                        difference, duration - difference);
                }

                if (force || difference > VideoSyncTolerance)
                {
                    _mediaPlayer.Time = position;
                }
            });
        }
        private async Task ExtractPS3PKG(string file)
        {
            var dtaBytes = Tools.ReadSongsDTAFromPKG(file);
            var parser = new DTAParser();

            if (dtaBytes == null ||
                !parser.ReadDTA(dtaBytes) ||
                !parser.Songs.Any())
            {
                throw new InvalidDataException(
                    "Unable to read song metadata from the PS3 package.");
            }

            if (parser.Songs.Count != 1)
            {
                throw new InvalidDataException(
                    "Please select a single song, not a pack.");
            }

            await loadDefaults().ConfigureAwait(true);

            var outFolder = CreateSongWorkSubfolder("ps3");

            if (!Tools.ExtractPS3PKG(file, outFolder))
            {
                throw new InvalidDataException(
                    "Failed to extract the PS3 package.");
            }

            var dta = Directory.GetFiles(
                outFolder, "songs.dta", SearchOption.AllDirectories);

            if (dta.Length != 1)
            {
                throw new InvalidDataException(
                    "Unable to locate a single songs.dta in the package.");
            }

            await LoadRockBandDta(dta[0], false).ConfigureAwait(true);
        }

        public bool ExtractFPKG(
            string pkgPath,
            string outPath,
            bool requireSingleSong = true,
            string passcode = null)
        {
            if (!File.Exists(pkgPath) ||
                string.IsNullOrWhiteSpace(outPath))
            {
                return false;
            }

            if (Tools.GetPkgType(pkgPath) != PkgType.PS4)
            {
                MessageBox.Show("Not a valid PS4 .pkg file", "Visualizer", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);

                return false;
            }

            try
            {
                string root = Path.GetFullPath(outPath);
                Tools.DeleteFolder(root, true);
                Directory.CreateDirectory(root);

                // Require an empty extraction directory.
                if (Directory.EnumerateFileSystemEntries(root).Any()) return false;

                string rootPrefix = root.TrimEnd(
                    Path.DirectorySeparatorChar,
                    Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;

                // Read the package metadata without memory mapping.
                Pkg pkg;

                using (var s = File.OpenRead(pkgPath))
                {
                    pkg = new PkgReader(s).ReadPkg();
                }

                var ekpfs = EkPfsFromPasscode(pkg, passcode);

                long pfsOffset = checked((long)pkg.Header.pfs_image_offset);
                long pfsSize = checked((long)pkg.Header.pfs_image_size);

                // Open the package using a regular FileStream.
                using (var fs = File.OpenRead(pkgPath))
                {
                    if (pfsOffset < 0 ||
                        pfsSize <= 0 ||
                        pfsOffset > fs.Length ||
                        pfsSize > fs.Length - pfsOffset)
                    {
                        throw new InvalidDataException("Invalid PFS image offset or size.");
                    }

                    using (var reader = new LibOrbisPkg.Util.StreamReader(
                        fs, pfsOffset))
                    {
                        var outerPfs = new PfsReader(
                            reader,
                            pkg.Header.pfs_flags,
                            ekpfs,
                            null,
                            null);

                        var pfsImage = outerPfs.GetFile("pfs_image.dat");

                        if (pfsImage == null)
                        {
                            throw new InvalidDataException(
                                "Missing inner PFS image.");
                        }

                        var inner = new PfsReader(
                            new PFSCReader(pfsImage.GetView()));

                        var files = inner.GetAllFiles().ToList();

                        int songCount = files.Count(f =>
                            f.FullName.EndsWith(
                                ".songdta_ps4",
                                StringComparison.OrdinalIgnoreCase));

                        if (songCount == 0)
                        {
                            MessageBox.Show(
                                $"{Path.GetFileName(pkgPath)}\n" +
                                "No Rock Band 4 song metadata was found in this .pkg file.",
                                "Visualizer",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);

                            return false;
                        }

                        if (requireSingleSong && songCount > 1)
                        {
                            MessageBox.Show(
                                $"{Path.GetFileName(pkgPath)}\n" +
                                $"This package contains {songCount} songs.\n" +
                                "Visualizer only supports individual song .pkg files.\n" +
                                "Try dePACKing with Quick Pack Editor.",
                                "Visualizer",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);

                            return false;
                        }

                        // Reuse a single 64 KB buffer for all files.
                        var buffer = new byte[0x10000];

                        foreach (var f in files)
                        {
                            string relativePath = f.FullName
                                .Replace('\\', '/')
                                .TrimStart('/');

                            // Reject unsafe archive filenames.
                            var parts = relativePath.Split('/');

                            if (parts.Any(p =>
                                string.IsNullOrEmpty(p) ||
                                p == "." ||
                                p == ".." ||
                                p.IndexOfAny(
                                    Path.GetInvalidFileNameChars()) >= 0))
                            {
                                throw new IOException("Invalid archive path: " + f.FullName);
                            }

                            string path = Path.GetFullPath(
                                Path.Combine(
                                    root,
                                    relativePath.Replace(
                                        '/', Path.DirectorySeparatorChar)));

                            // Never extract outside the destination.
                            if (!path.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
                            {
                                throw new IOException("Unsafe archive path: " + f.FullName);
                            }

                            Directory.CreateDirectory(
                                Path.GetDirectoryName(path));

                            long remaining = f.size;
                            long position = 0;

                            using (var view = f.GetView())
                            using (var file = new FileStream(
                                path,
                                FileMode.CreateNew,
                                FileAccess.Write))
                            {
                                file.SetLength(remaining);

                                while (remaining > 0)
                                {
                                    int toRead = (int)Math.Min(
                                        remaining, buffer.Length);

                                    view.Read(
                                        position, buffer, 0, toRead);

                                    file.Write(buffer, 0, toRead);

                                    position += toRead;
                                    remaining -= toRead;
                                }
                            }
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("FPKG extraction failed: " + ex);
                return false;
            }
        }

        private static byte[] EkPfsFromPasscode(Pkg pkg, string passcode)
        {
            if (passcode == null || passcode == "" || passcode == "fake")
                return pkg.GetEkpfs();
            else
                return LibOrbisPkg.Util.Crypto.ComputeKeys(pkg.Header.content_id, passcode, 1);
        }

        private async Task ExtractPS4PKG(string file)
        {
            await loadDefaults().ConfigureAwait(true);

            var outFolder = CreateSongWorkSubfolder("ps4");

            if (!ExtractFPKG(file, outFolder))
                return;

            var dta = Directory.GetFiles(
                outFolder,
                "*.songdta_ps4",
                SearchOption.AllDirectories);

            if (dta.Length != 1)
                return;

            await loadPS4Files(dta[0], false)
                .ConfigureAwait(true);
        }                    

        private void exportPowerGigAudio_Click(object sender, EventArgs e)
        {
            ShowSongSaveMessage((ToolStripMenuItem)(sender), "Power Gig");
        }

        private static SongData CreateRockRevolutionMetadata(
    RockRevolutionSong rrSong)
        {
            var song = new SongData();
            song.Initialize();

            song.Name = rrSong.Title;
            song.Artist = rrSong.Artist;
            song.InternalName = rrSong.SongID;
            song.ShortName = rrSong.SongID;
            song.ChartAuthor = "Zoë Mode";

            song.YearReleased = rrSong.Year;
            song.Length = rrSong.Length;
            song.BPM = rrSong.BPM;

            song.PreviewStart = rrSong.PreviewStart;
            song.PreviewEnd = rrSong.PreviewEnd;

            song.GuitarDiff = rrSong.GuitarDifficulty;
            song.BassDiff = rrSong.BassDifficulty;
            song.DrumsDiff = rrSong.DrumsDifficulty;

            song.ChannelsDrums = 2;
            song.ChannelsDrumsStart = 0;

            song.ChannelsBass = 2;
            song.ChannelsBassStart = 2;

            song.ChannelsGuitar = 2;
            song.ChannelsGuitarStart = 4;

            song.ChannelsTotal = 8;

            song.Gender = rrSong.Gender;
            song.FilePath = rrSong.FSBPath;
            song.Multitrack = true;

            return song;
        }

        private async Task LoadRockRevolution(string file)
        {
            if (!RockRevolutionSong.IsSongFile(file))
                return;

            await loadDefaults().ConfigureAwait(true);

            picWorking.Visible = true;

            try
            {
                var rrSong = RockRevolutionSong.Read(file);

                var song = CreateRockRevolutionMetadata(rrSong);

                var workspace =
                    CreateSongWorkSubfolder("rockrevolution");

                var stems = await Task.Run(() =>
                {
                    if (!RockRevolutionAudio.IsFFmpegAvailable())
                    {
                        throw new InvalidOperationException(
                            "FFmpeg is required for Rock Revolution playback.");
                    }

                    return RockRevolutionAudio.Decode(
                        rrSong.FSBPath, workspace);

                }).ConfigureAwait(true);

                ConfigureLooseAudioFiles(
                    stems.Values.ToArray());

                Parser.Songs = new List<SongData> { song };

                lblLyrics.Visible = false;

                loadDTA();

                await DownloadAlbumArt(new ArtworkRequest
                {
                    Artist = song.Artist,
                    TrackTitle = song.Name,
                    ReleaseYear = song.YearReleased
                }).ConfigureAwait(true);

                Height = maxHeight;

                picPlayPause.Cursor = Cursors.Hand;
                picStop.Cursor = Cursors.Hand;

                if (picAutoPlay.Tag.ToString() == "autoplay")
                {
                    await StartPlayback().ConfigureAwait(true);
                }
            }
            catch
            {
                StopPlayback();
                ClearSongWorkFolder();

                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;

                throw;
            }
            finally
            {
                picWorking.Visible = false;
            }
        }

        private async Task LoadGuitarPraise(string dpo)
        {
            await loadDefaults().ConfigureAwait(true);

            picWorking.Visible = true;

            try
            {
                var workspace =
                    CreateSongWorkSubfolder("guitarpraise");

                var gp = await Task.Run(() =>
                {
                    GuitarPraiseConverter.LoadSongDatabase(
                        Path.Combine(Application.StartupPath,
                            "bin", "GuitarPraiseSongs.xml"));

                    var result = GuitarPraiseConverter.ReadSong(
                        dpo, false);

                    if (result == null)
                    {
                        throw new InvalidDataException(
                            "Unable to read Guitar Praise song.");
                    }

                    var stems = new Dictionary<string, string>
            {
                { "backing", result.BackingAudioPath },
                { "guitar", result.GuitarAudioPath },
                { "bass", result.BassAudioPath }
            };

                    foreach (var stem in stems)
                    {
                        if (!File.Exists(stem.Value))
                        {
                            if (stem.Key == "backing")
                            {
                                throw new FileNotFoundException(
                                    "Missing Guitar Praise backing audio.");
                            }

                            continue;
                        }

                        var output = Path.Combine(
                            workspace, stem.Key + ".ogg");

                        File.WriteAllBytes(output,
                            GuitarPraiseConverter.DecodeAudio(
                                stem.Value));
                    }

                    return result;

                }).ConfigureAwait(true);

                // Determine duration from the already decoded backing.
                InitBass();

                var backing = Path.Combine(
                    workspace, "backing.ogg");

                var stream = Bass.BASS_StreamCreateFile(
                    backing, 0L, 0L,
                    BASSFlag.BASS_STREAM_DECODE |
                    BASSFlag.BASS_SAMPLE_FLOAT);

                if (stream == 0)
                {
                    throw new InvalidDataException(
                        "Unable to open Guitar Praise audio.");
                }

                try
                {
                    var bytes = Bass.BASS_ChannelGetLength(stream);

                    if (bytes > 0)
                    {
                        gp.LengthMs = (int)Math.Round(
                            Bass.BASS_ChannelBytes2Seconds(
                                stream, bytes) * 1000.0);
                    }
                }
                finally
                {
                    Bass.BASS_StreamFree(stream);
                }

                var song = new SongData();
                song.Initialize();

                song.Name = gp.Title;
                song.Artist = gp.Artist;
                song.Album = gp.Album;
                song.YearReleased = gp.Year;
                song.Length = gp.LengthMs;

                song.InternalName = gp.SongID;
                song.ShortName = gp.SongID;
                song.ChartAuthor = "Digital Praise";
                song.Genre = "Christian Rock";
                song.FilePath = gp.BackingAudioPath;
                song.Multitrack = true;

                song.ChannelsGuitar = File.Exists(
                    Path.Combine(workspace, "guitar.ogg")) ? 2 : 0;

                song.ChannelsBass = File.Exists(
                    Path.Combine(workspace, "bass.ogg")) ? 2 : 0;

                Parser.Songs = new List<SongData> { song };

                ConfigureLooseAudioFiles(
                    Directory.GetFiles(workspace, "*.ogg"));

                // Optional MIDI and lyrics.
                var midi = Path.Combine(workspace, "notes.mid");

                var converted = await Task.Run(() =>
                    GuitarPraiseConverter.CreateMidi(gp, midi))
                    .ConfigureAwait(true);

                if (!converted)
                {
                    Tools.DeleteFile(midi);
                }

                ReadOptionalGameLyrics(song, midi);

                // Preserve existing placeholder difficulty indicators.
                if (MIDITools.MIDI_Chart.Guitar.ChartedNotes.Any())
                {
                    song.GuitarDiff = 1;
                }

                if (MIDITools.MIDI_Chart.Bass.ChartedNotes.Any())
                {
                    song.BassDiff = 1;
                }

                loadDTA();

                // Prefer the game's supplied artwork.
                if (File.Exists(gp.AlbumArtPath))
                {
                    getImage(gp.AlbumArtPath);
                }
                else
                {
                    await DownloadAlbumArt(new ArtworkRequest
                    {
                        Album = song.Album,
                        TrackTitle = song.Name,
                        Artist = song.Artist,
                        ReleaseYear = song.YearReleased
                    }).ConfigureAwait(true);
                }

                Height = maxHeight;
                picPlayPause.Cursor = Cursors.Hand;
                picStop.Cursor = Cursors.Hand;

                if (picAutoPlay.Tag.ToString() == "autoplay")
                {
                    await StartPlayback().ConfigureAwait(true);
                }
            }
            catch
            {
                StopPlayback();
                ClearSongWorkFolder();

                picPlayPause.Cursor = Cursors.No;
                picStop.Cursor = Cursors.No;

                throw;
            }
            finally
            {
                picWorking.Visible = false;
            }
        }

        private void exportBandFuseAudio_Click(object sender, EventArgs e)
        {
            ShowSongSaveMessage((ToolStripMenuItem)(sender), "BandFuse");
        }           

        private void exportYARGAudio_Click(object sender, EventArgs e)
        {
            ShowSongSaveMessage((ToolStripMenuItem)(sender), "YARG");
        }

        private void mnuToolStripSeparator_Custom_Paint(Object sender, PaintEventArgs e)
        {
            ToolStripSeparator sep = (ToolStripSeparator)sender;

            e.Graphics.FillRectangle(new SolidBrush(Color.FromName("GradientInactiveCaption")), 0, 0, sep.Width, sep.Height);

            e.Graphics.DrawLine(new Pen(Color.White), 30, sep.Height / 2, sep.Width - 4, sep.Height / 2);

        }

        private void txtTrack_TextChanged(object sender, EventArgs e)
        {
            picVisualizer.Invalidate();
            if (reset) return;
            MeasureAlbum();
        }

        private void lblLyrics_Paint(object sender, PaintEventArgs e)
        {
            if (MIDITools == null) return;
            if (MIDITools.PhrasesVocals == null) return;
            if (!MIDITools.PhrasesVocals.Phrases.Any()) return;
            if (MIDITools.LyricsVocals == null) return;
            if (!MIDITools.LyricsVocals.Lyrics.Any()) return;
            var phrases = MIDITools.PhrasesVocals.Phrases;

            var lyrics = MIDITools.LyricsVocals.Lyrics;
            if (lyricsFixed.Checked)
            {
                DrawLyricsStatic(phrases, lblLyrics, Color.White, e.Graphics);
            }
            else if (lyricsScrolling.Checked)
            {
                DrawLyricsScrolling(lyrics, lblLyrics, Color.White, e.Graphics);
            }
            else
            {
                DrawLyricsKaraoke(phrases, lyrics, lblLyrics, lyricColor, e.Graphics);
            }
        }

        private readonly Color lyricColor = Color.Yellow;
        private readonly Color LabelBackgroundColor = Color.FromArgb(127, 40, 40, 40);
        private void DrawLyricsKaraoke(IEnumerable<LyricPhrase> phrases, IEnumerable<Lyric> lyrics, Control label, Color color, Graphics graphics)
        {
            var time = GetCorrectedTime();
            var doWholeWordsLyrics = useWholeWords.Checked;
            label.Text = "";
            using (var pen = new SolidBrush(LabelBackgroundColor))
            {
                graphics.FillRectangle(pen, label.ClientRectangle);
            }
            LyricPhrase line = null;
            foreach (var lyric in phrases.TakeWhile(lyric => lyric.PhraseStart <= time).Where(lyric => lyric.PhraseEnd >= time))
            {
                line = lyric;
            }
            if (line == null || string.IsNullOrEmpty(line.PhraseText)) return;
            var measure = TextRenderer.MeasureText(ProcessLine(line.PhraseText, doWholeWordsLyrics), label.Font);
            var left = (label.Width - measure.Width) / 2;
            TextRenderer.DrawText(graphics, ProcessLine(line.PhraseText, doWholeWordsLyrics), label.Font, new Point(left, 0), Color.White);
            var line2 = lyrics.Where(lyr => !(lyr.Start < line.PhraseStart)).TakeWhile(lyr => !(lyr.Start > time)).Aggregate("", (current, lyr) => current + " " + lyr.Text);
            if (string.IsNullOrEmpty(line2)) return;
            TextRenderer.DrawText(graphics, ProcessLine(line2, doWholeWordsLyrics), label.Font, new Point(left, 0), color);
        }

        private void DrawLyricsStatic(IEnumerable<LyricPhrase> phrases, Control label, Color color, Graphics graphics)
        {
            var time = GetCorrectedTime();
            var doWholeWordsLyrics = useWholeWords.Checked;
            label.Text = "";
            using (var pen = new SolidBrush(LabelBackgroundColor))
            {
                graphics.FillRectangle(pen, label.ClientRectangle);
            }
            LyricPhrase phrase = null;
            foreach (var lyric in phrases.TakeWhile(lyric => lyric.PhraseStart <= time).Where(lyric => lyric.PhraseEnd >= time))
            {
                phrase = lyric;
            }
            string line;
            try
            {
                line = phrase == null || string.IsNullOrEmpty(phrase.PhraseText.Trim()) ? GetMusicNotes() : ProcessLine(phrase.PhraseText, doWholeWordsLyrics);
            }
            catch (Exception)
            {
                line = GetMusicNotes();
            }
            var measure = TextRenderer.MeasureText(ProcessLine(line, doWholeWordsLyrics), label.Font);
            var left = (label.Width - measure.Width) / 2;
            TextRenderer.DrawText(graphics, line, label.Font, new Point(left, 0), color);
        }

        private void DrawLyricsScrolling(List<Lyric> lyrics, Control label, System.Drawing.Color color, Graphics graphics)
        {           
            var time = GetCorrectedTime();
            var playbackWindow = 3.0;
            label.Text = "";
            using (var pen = new SolidBrush(LabelBackgroundColor))
            {
                graphics.FillRectangle(pen, label.ClientRectangle);
            }
            for (var i = 0; i < lyrics.Count(); i++)
            {
                if (lyrics[i].Start < time) continue;
                if (lyrics[i].Start > time + playbackWindow) return;
                var left = (int)(((lyrics[i].Start - time) / playbackWindow) * label.Width);
                TextRenderer.DrawText(graphics, ProcessLine(lyrics[i].Text, true), label.Font, new Point(left, 0), color);
            }
        }

        private double GetCorrectedTime()
        {
            if (Parser.Songs == null || !Parser.Songs.Any())
                return 0.0;

            var song = Parser.Songs[0];

            var time = PlaybackSeconds - (BassBuffer / 1000.0);

            if (song.IsSoundSystem)
            {
                time += (song.AudioOffset + 1850) / 1000.0;
            }
            else
            {
                time -= song.PSDelay / 1000.0;
            }

            return time;
        }

        private string GetMusicNotes()
        {
            //"♫ ♫ ♫ ♫"
            var quarter = (int)((PlaybackSeconds - (int)PlaybackSeconds) * 100);
            string notes;
            if (quarter >= 0 && quarter < 25)
            {
                notes = "♫";
            }
            else if (quarter >= 25 && quarter < 50)
            {
                notes = "♫ ♫";
            }
            else if (quarter >= 50 && quarter < 75)
            {
                notes = "♫ ♫ ♫";
            }
            else
            {
                notes = "♫ ♫ ♫ ♫";
            }
            return notes;
        }

        private static string ProcessLine(string line, bool clean)
        {
            if (line == null) return "";
            string newline;
            if (clean)
            {
                newline = line.Replace("$", "");
                newline = newline.Replace("#", "");
                newline = newline.Replace("^", "");
                newline = newline.Replace("- + ", "");
                newline = newline.Replace("+- ", "");
                newline = newline.Replace("- ", "");
                newline = newline.Replace(" + ", " ");
                newline = newline.Replace(" +", "");
                newline = newline.Replace("+ ", "");
                newline = newline.Replace("+-", "");
                newline = newline.Replace("=", "-");
                newline = newline.Replace("§", " ");// Replace("§", "‿");
                newline = newline.Replace("- ", "-").Trim();
                if (newline.EndsWith("+", StringComparison.Ordinal))
                {
                    newline = newline.Substring(0, newline.Length - 1).Trim();
                }
                if (newline.EndsWith("-", StringComparison.Ordinal))
                {
                    newline = newline.Substring(0, newline.Length - 1);
                }
            }
            else
            {
                newline = line;
            }
            return newline.Replace("/", "").Replace("§", " ").Trim();
        }

        private void lyricsKaraoke_Click(object sender, EventArgs e)
        {
            lyricsKaraoke.Checked = true;
            lyricsFixed.Checked = false;
            lyricsScrolling.Checked = false;
        }

        private void lyricsScrolling_Click(object sender, EventArgs e)
        {
            lyricsKaraoke.Checked = false;
            lyricsFixed.Checked = false;
            lyricsScrolling.Checked = true;
        }

        private void lyricsFixed_Click(object sender, EventArgs e)
        {
            lyricsKaraoke.Checked = false;
            lyricsFixed.Checked = true;
            lyricsScrolling.Checked = false;
        }

        private void useWholeWords_Click(object sender, EventArgs e)
        {
            useWholeWords.Checked = true;
            useSyllables.Checked = false;
        }

        private void useSyllables_Click(object sender, EventArgs e)
        {
            useSyllables.Checked = true;
            useWholeWords.Checked = false;
        }

        private void exportFNFAudio_Click(object sender, EventArgs e)
        {
            ShowSongSaveMessage((ToolStripMenuItem)(sender), "Fortnite Festival");
        }

        private void ShowSongSaveMessage(ToolStripMenuItem menu, string game)
        {
            if (!menu.Checked) return;
            MessageBox.Show("With this option enabled, Visualizer won't play back the audio of your " + game + " song\nOnce it exports it to an audio file it will stop\nTo get started, drag/drop your song again\n\nIf you want to be able to play the songs instead, you must disable this option", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private int CreateFortniteAudioStream(string audio)
        {
            var flags = BASSFlag.BASS_STREAM_DECODE |
                        BASSFlag.BASS_SAMPLE_FLOAT;

            var extension = Path.GetExtension(audio)
                .ToLowerInvariant();

            if (extension == ".opus" || extension == ".fogg")
            {
                return BassOpus.BASS_OPUS_StreamCreateFile(
                    audio, 0L, 0L, flags);
            }

            return Bass.BASS_StreamCreateFile(
                audio, 0L, 0L, flags);
        }

        private bool ConfigureFortniteAudio(string audio)
        {
            InitBass();

            var stream = CreateFortniteAudioStream(audio);

            if (stream == 0)
                return false;

            try
            {
                var info = Bass.BASS_ChannelGetInfo(stream);

                if (info == null || info.chans != 10)
                    return false;

                var song = Parser.Songs[0];

                song.ChannelsDrums = 2;
                song.ChannelsDrumsStart = 0;

                song.ChannelsBass = 2;
                song.ChannelsBassStart = 2;

                song.ChannelsGuitar = 2;
                song.ChannelsGuitarStart = 4;

                song.ChannelsVocals = 2;
                song.ChannelsVocalsStart = 6;

                song.ChannelsKeys = 0;
                song.ChannelsCrowd = 0;
                song.ChannelsTotal = 10;

                song.AttenuationValues = string.Join(
                    " ", Enumerable.Repeat("0", 10));

                song.OriginalAttenuationValues =
                    song.AttenuationValues;

                song.PanningValues = string.Join(
                    " ", Enumerable.Repeat("-1 1", 5));

                var length = Bass.BASS_ChannelGetLength(stream);

                if (length > 0)
                {
                    song.Length = (int)Math.Round(
                        Bass.BASS_ChannelBytes2Seconds(
                            stream, length) * 1000.0);
                }

                fortniteAudioPath = audio;
                isFortniteMultichannel = true;

                return true;
            }
            finally
            {
                Bass.BASS_StreamFree(stream);
            }
        }        

        private void segoeUIToolStrip_Click(object sender, EventArgs e)
        {
            ActiveFont = "Segoe UI";
            UncheckAllFonts((ToolStripMenuItem)sender);
        }

        private void verdanaToolStrip_Click(object sender, EventArgs e)
        {
            ActiveFont = "Verdana";
            UncheckAllFonts((ToolStripMenuItem)sender);
        }

        private void yearJoystick_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (string.IsNullOrWhiteSpace(txtYear.Text)) return;
            mouseX = MousePosition.X;
            mouseY = MousePosition.Y;
            if (yearJoystick.Cursor == Cursors.Hand)
            {
                yearJoystick.Image = null;
                yearJoystick.Cursor = Cursors.NoMove2D;
            }
            else if (yearJoystick.Cursor == Cursors.NoMove2D)
            {
                yearJoystick.Cursor = Cursors.Hand;
                yearJoystick.Image = Resources.moveall;
            }
        }

        private void yearJoystick_MouseMove(object sender, MouseEventArgs e)
        {
            if (yearJoystick.Cursor != Cursors.NoMove2D) return;
            if (MousePosition.X != mouseX)
            {
                if (MousePosition.X > mouseX)
                {
                    yearX = yearX + (MousePosition.X - mouseX);
                }
                else if (MousePosition.X < mouseX)
                {
                    yearX = yearX - (mouseX - MousePosition.X);
                }
                mouseX = MousePosition.X;
            }
            picVisualizer.Invalidate();
            if (MousePosition.Y == mouseY) return;
            if (MousePosition.Y > mouseY)
            {
                yearY = yearY + (MousePosition.Y - mouseY);
            }
            else if (MousePosition.Y < mouseY)
            {
                yearY = yearY - (mouseY - MousePosition.Y);
            }
            mouseY = MousePosition.Y;
            picVisualizer.Invalidate();
        }

        private async void picLastFM_MouseClick(object sender, MouseEventArgs e)
        {
            if (IsSongLoadInProgress || _videoClosing)
                return;

            _loadingInput = true;
            try
            {
                if (e.Button != MouseButtons.Left) return;
                if (string.IsNullOrEmpty(songArtist) && !string.IsNullOrEmpty(txtArtist.Text))
                {
                    songArtist = txtArtist.Text;
                }
                else if (Parser.Songs != null && Parser.Songs.Count > 0)
                {
                    songArtist = Parser.Songs[0].Artist;
                }
                if (string.IsNullOrEmpty(songAlbum) && !string.IsNullOrEmpty(txtAlbum.Text))
                {
                    songAlbum = txtAlbum.Text;
                }
                else if (Parser.Songs != null && Parser.Songs.Count > 0)
                {
                    songAlbum = Parser.Songs[0].Album;
                }
                var songTitle = "";
                if (!string.IsNullOrEmpty(txtSong.Text))
                {
                    songTitle = txtSong.Text;
                }
                else if (Parser.Songs != null && Parser.Songs.Count > 0)
                {
                    songTitle = Parser.Songs[0].Name;
                }
                var year = 0;
                try
                {
                    year = Convert.ToInt16(txtYear.Text);
                }
                catch
                {
                    year = 0;
                }
                ArtworkRequest request = new ArtworkRequest
                {
                    Album = songAlbum,
                    TrackTitle = songTitle,
                    Artist = songArtist,
                    ReleaseYear = year
                };
                await DownloadAlbumArt(request).ConfigureAwait(true);
            }
            catch { }
            finally
            {
                _loadingInput = false;
            }
        }

        private void exportAlbumArtFile_Click(
    object sender, EventArgs e)
        {
            if (RESOURCE_ALBUM_ART == null)
            {
                MessageBox.Show(
                    "There is no image to export",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Exclamation);

                return;
            }

            using (var dialog = new SaveFileDialog
            {
                InitialDirectory = Tools.CurrentFolder,
                Filter = "PNG Image|*.png",
                Title = "Export album art file...",
                FileName = "album.png"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK)
                    return;

                using (var stream = new MemoryStream())
                {
                    RESOURCE_ALBUM_ART.Save(
                        stream, ImageFormat.Png);

                    File.WriteAllBytes(
                        dialog.FileName, stream.ToArray());
                }
            }
        }

        private void autoplayMusicVideos_Click(
            object sender, EventArgs e)
        {
            if (!autoplayMusicVideos.Checked)
            {
                StopSongVideo(false);
            }
            else if (Bass.BASS_ChannelIsActive(BassMixer) ==
                     BASSActive.BASS_ACTIVE_PLAYING)
            {
                PlayVideo();
            }
        }

        private void exportGHWTDEAudio_Click(object sender, EventArgs e)
        {
            ShowSongSaveMessage((ToolStripMenuItem)(sender), "GHWT:DE");
        }
    }   
}

public class DJHeroTrack
{
    public string IDTag { get; set; }
    public string FolderLocation { get; set; }
    public List<string> MixArtists { get; set; }
    public List<string> MixNames { get; set; }
}