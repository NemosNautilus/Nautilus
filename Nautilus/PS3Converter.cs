using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Nautilus.Properties;
using Nautilus.x360;
using SearchOption = System.IO.SearchOption;
using System.Drawing;
using NAudio.Midi;
using System.Drawing.Imaging;
using Un4seen.Bass;
using Un4seen.Bass.AddOn.Mix;
using Un4seen.Bass.AddOn.Enc;
using Un4seen.Bass.AddOn.EncOgg;
using NautilusFREE;

namespace Nautilus
{
    public partial class PS3Converter : Form
    {
        private DateTime endTime;
        private DateTime startTime;
        private readonly MainForm xMainForm;
        private string SongName;
        private string SongArtist;
        private string internalName;
        private readonly NemoTools Tools;
        private readonly MoggSplitter Splitter;
        private readonly DTAParser Parser;
        private readonly string MergedSongsFolder;
        private readonly string ToMergeFolder;
        private readonly string MergeDTA;
        private readonly nTools nautilus3;
        private int fixCounter;
        private int fixSuccess;
        private string fixFolder;
        private int fixIgnore;
        private List<string> conFiles;
        private const int BassBuffer = 1000;
        private int BassStream;
        private int BassMixer;
        private int currentChannel;
        private bool isLinosSpecial;

        public PS3Converter(MainForm xParent,
    Color ButtonBackColor, Color ButtonTextColor)
        {
            xMainForm = xParent;
            InitializeComponent();

            Tools = new NemoTools();
            Parser = new DTAParser();
            Splitter = new MoggSplitter();
            nautilus3 = new nTools();

            conFiles = new List<string>();

            var ps3Folder = Path.Combine(
                Application.StartupPath, "ps3");

            MergedSongsFolder = Path.Combine(
                ps3Folder, "Merged Songs") + "\\";

            ToMergeFolder = Path.Combine(
                ps3Folder, "Songs to Merge") + "\\";

            MergeDTA = Path.Combine(
                MergedSongsFolder, "songs.dta");

            Directory.CreateDirectory(MergedSongsFolder);
            Directory.CreateDirectory(ToMergeFolder);

            if (!File.Exists(MergeDTA))
            {
                File.Create(MergeDTA).Dispose();
            }

            mergeSongsToolStrip.Enabled = File.Exists(MergeDTA);
            managePackDTAFile.Enabled = File.Exists(MergeDTA);

            btnOnyx.BackColor = ButtonBackColor;
            btnOnyx.ForeColor = ButtonTextColor;

            btnOnyx.FlatAppearance.MouseOverBackColor =
                btnOnyx.BackColor == Color.Transparent
                    ? Color.FromArgb(127, Color.AliceBlue.R,
                        Color.AliceBlue.G, Color.AliceBlue.B)
                    : Tools.LightenColor(btnOnyx.BackColor);

            toolTip1.SetToolTip(lstLog,
               "This is the application log. Right click to export");
        }  

        private void Log(string message)
        {
            if (lstLog.InvokeRequired)
            {
                lstLog.Invoke(new MethodInvoker(() => lstLog.Items.Add(message)));
                lstLog.Invoke(new MethodInvoker(() => lstLog.SelectedIndex = lstLog.Items.Count - 1));
            }
            else
            {
                lstLog.Items.Add(message);
                lstLog.SelectedIndex = lstLog.Items.Count - 1;
            }
        }       
        
        public bool loadDTA(uint TitleID)
        {
            try
            {
                internalName = Parser.Songs[0].InternalName;
                SongName = Parser.Songs[0].Name;
                SongArtist = Parser.Songs[0].Artist;
                if (string.IsNullOrEmpty(SongArtist) && (TitleID == 0x454108B1 || TitleID == (uint)4294838225)) //for TBRB customs
                {
                    SongArtist = "The Beatles";
                }
                return (SongName != "" && SongArtist != "" && internalName != "");
            }
            catch (Exception ex)
            {
                Log("There was an error processing that songs.dta file");
                Log("The error says: " + ex.Message);
                return false;
            }
        }
                  
        private void HandleDragDrop(object sender, DragEventArgs e)
        {
            MessageBox.Show("This converter is permanently disabled. Use Onyx.", "Deprecated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        
        private void helpToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            MessageBox.Show("This converter is permanently disabled. Use Onyx.", "Deprecated", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void exportLogFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Tools.ExportLog(Text, lstLog.Items);
        }

        private void EnableDisable(bool enabled)
        {
            picWorking.Visible = !enabled;

            menuStrip1.Enabled = enabled;
            btnOnyx.Enabled = enabled;
            picOnyx.Enabled = enabled;

            lstLog.Cursor = enabled
                ? Cursors.Default
                : Cursors.WaitCursor;

            Cursor = enabled
                ? Cursors.Default
                : Cursors.WaitCursor;
        }

        private void HandleDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.All;
        }

        private void PS3Prep_Resize(object sender, EventArgs e)
        {
            picWorking.Left =
                (ClientSize.Width - picWorking.Width) / 2;
        }

        private void PS3Prep_Shown(object sender, EventArgs e)
        {            
            Log("Welcome to " + Text);
            Log("");
            Log(Text + " is now deprecated and is only left as part of Nautilus for legacy purposes and a few useful tools");
            Log("The tool suite Onyx Music Game Toolkit does a significantly much better job at creating PS3 customs and it is");
            Log("highly recommended that you use that tool instead");
            Log("Click the Onyx button to visit the Onyx Music Game Toolkit Github repository");
            Log("");          
        }  

        private void mergeSongsToolStrip_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("This will merge songs that have already been converted to PS3 format with your existing songs and combine their songs.dta files\n\nTo start, copy all the songs you want to merge to the 'Songs to Merge' folder\n\nPress OK when you're ready to start", "Merge Songs Tool", MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
            {
                return;
            }
            Log("Merging songs...");
            try
            {
                var counter = 0;
                var DTAs = Directory.GetFiles(ToMergeFolder, "songs.dta", SearchOption.AllDirectories);
                if (!DTAs.Any())
                {
                    Log("No songs found in 'Songs to Merge' directory");
                    return;
                }
                var folders = DTAs.Select(Path.GetDirectoryName).ToList();
                if (!folders.Any())
                {
                    Log("No songs found in 'Songs to Merge' directory");
                    return;
                }
                foreach (var song in folders)
                {
                    var skip = false;
                    var dirs = Directory.GetDirectories(song);
                    foreach (var dir in dirs)
                    {
                        var newdir = MergedSongsFolder + dir.Replace(song, "") + "\\";
                        if (Directory.Exists(newdir))
                        {
                            Log("Song folder '" + dir.Replace(song + "\\", "") + "' already exists in 'Merged Songs' folder, skipping...");
                            skip = true;
                            continue;
                        }
                        Directory.CreateDirectory(newdir + "gen\\");
                        var files = Directory.GetFiles(dir);
                        foreach (var file in files)
                        {
                            Tools.MoveFile(file, newdir + Path.GetFileName(file));
                        }
                        files = Directory.GetFiles(dir + "\\gen\\");
                        foreach (var file in files)
                        {
                            Tools.MoveFile(file, newdir + "gen\\" + Path.GetFileName(file));
                        }
                    }
                    if (skip) continue;
                    var sr = new StreamReader(song + "\\songs.dta");
                    var sw = new StreamWriter(MergeDTA, true);
                    sw.Write(sr.ReadToEnd());
                    sr.Dispose();
                    sw.Dispose();
                    counter++;
                    Tools.DeleteFolder(song, true);
                }
                Log(counter == 0 ? "No songs merged" : "Merged " + counter + " " + (counter > 1 ? "songs" : "song") + " successfully");
                if (counter == 0)
                    return;

                if (MessageBox.Show(
                    "Would you also like to correct the song IDs in the merged DTA?",
                    Text,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }
                Log("A total of " + counter + " song IDs were merged into the existing DTA file");
                Log("Beginning batch replacing of song IDs with unique numeric values");
                doIDReplace(MergeDTA, true);
            }
            catch (Exception ex)
            {
                Log("Failed to merge songs");
                Log("Error says: " + ex.Message);
            }
        }

        private void managePackDTAFile_Click(object sender, EventArgs e)
        {
            Log("Sending songs.dta file to Quick Pack Editor...");
            var newQuickPack = new QuickPackEditor(xMainForm, Color.FromArgb(200, 90, 195, 73), Color.White, MergeDTA);
            newQuickPack.ShowDialog();
            if (!File.Exists(MergedSongsFolder + "deleted.txt"))
            {
                Log("Quick Pack Editor closed: no songs were removed from the songs.dta file");
                return;
            }
            var deleted = new List<string>();
            var sr = new StreamReader(MergedSongsFolder + "deleted.txt");
            while (sr.Peek() > -1)
            {
                deleted.Add(Tools.GetConfigString(sr.ReadLine()));
            }
            sr.Dispose();
            Tools.DeleteFile(MergedSongsFolder + "deleted.txt");
            Log("Quick Pack Editor closed: " + deleted.Count + (deleted.Count > 1 ? " songs were" : " song was") + " removed from the songs.dta file");
            var message = "The following " + (deleted.Count > 1 ? "songs were" : "song was") + " removed from the songs.dta file:\n";
            message = deleted.Aggregate(message, (current, line) => current + "\n" + line);
            message = message + "\n\nDo you want to remove the corresponding song " + (deleted.Count > 1 ? "folders" : "folder") + "?";
            if (MessageBox.Show(message, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                Log("No song folders deleted");
                return;
            }
            foreach (var folder in from line in deleted let index = line.IndexOf("::", StringComparison.Ordinal) select line.Substring(index + 2, line.Length - index - 2).Trim())
            {
                Log("Sending folder '" + folder + "' from 'Merged Songs' directory to Recycle Bin");
                Tools.SendtoTrash(MergedSongsFolder + folder, true);
            }
            Log("Deleted " + deleted.Count + " song " + (deleted.Count > 1 ? "folders" : "folder"));
        }        

        private void PS3Converter_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!picWorking.Visible)
            {
                return;
            }
            MessageBox.Show("Please wait until the current process finishes", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            e.Cancel = true;
        }  

        private void batchChangeIDsToNumeric_Click(object sender, EventArgs e)
        {            
            var ofd = new OpenFileDialog
            {
                InitialDirectory = MergedSongsFolder,
                Title = "Select DTA file to edit",
                Multiselect = false,
                Filter = "DTA Files(*.dta)|*.dta"
            };
            if (ofd.ShowDialog() != DialogResult.OK) return;
            if (string.IsNullOrWhiteSpace(ofd.FileName)) return;
            doIDReplace(ofd.FileName);
        }
        
        private bool doIDReplace(string dta, bool hide_message = false)
        {
            var counter = 0;
            try
            {
                var sr = new StreamReader(dta);
                var lines = new List<string>();
                while (sr.Peek() > 0)
                {
                    lines.Add(sr.ReadLine());
                }
                sr.Dispose();
                var sw = new StreamWriter(dta, false);
                foreach (var line in lines)
                {
                    var newline = line;
                    if (line.Contains("song_id") && !line.Contains(";ORIG_ID=") && !line.TrimStart().StartsWith(";"))
                    {
                        var origID = Parser.GetSongID(line);
                        if (!Parser.IsNumericID(line) || (Parser.GetSongID(line).StartsWith("1000") && Parser.GetSongID(line).Length == 10)) //only if not already a numeric ID or it has the default 1000 MAGMA C3 Author ID
                        {                            
                            newline = ";ORIG_ID=" + origID;
                            sw.WriteLine(newline);
                            var corrector = new SongIDCorrector();
                            var newID = corrector.ShortnameToSongID(Parser.Songs[0].ShortName);
                            newline = "   ('song_id' " + newID + ")";
                            Log($"Song has an incorrect ID: {origID} - replacing with a correct ID: {newID}");
                            counter++;                            
                        }
                        else
                        {
                            Log($"This song already has a correct ID: {origID} - leaving the song ID alone");
                        }
                    }
                    if (newline.Trim() != "")
                    {
                        sw.WriteLine(newline);
                    }
                }
                sw.Dispose();
                if (!hide_message)
                {
                    MessageBox.Show("Process completed without any errors\nReplaced IDs for " + counter + (counter == 1 ? " song" : " songs") + "\n\nOnly custom songs without numeric IDs and default author IDs were edited", Text, MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("There was an error editing that DTA file\nThe error says: " + ex.Message, Text,
                                MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
            if (counter == 0)
            {
                Log("No song IDs were replaced with unique numeric values");
                return false;
            }
            else
            {
                Log("Successfully replaced " + counter + " song IDs with unique numeric values");
                return true;
            }
        }      

        private void AddAudioToMixer(string audioFile, int audioChannels)
        {
            BassStream = Bass.BASS_StreamCreateFile(audioFile, 0L, File.ReadAllBytes(audioFile).Length, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_SAMPLE_FLOAT);
            var stream_info = Bass.BASS_ChannelGetInfo(BassStream);
            if (stream_info.chans == 0) return;
            BassMix.BASS_Mixer_StreamAddChannel(BassMixer, BassStream, BASSFlag.BASS_MIXER_MATRIX);
            var matrix = GetMatrix(currentChannel, stream_info.chans, audioChannels);
            BassMix.BASS_Mixer_ChannelSetMatrix(BassStream, matrix);
            currentChannel += stream_info.chans;
        }

        private float[,] GetMatrix(int currentChannel, int channelCount, int audioChannels)
        {
            var matrix = new float[audioChannels, channelCount];
            var vol = (float)1.0;
            if (channelCount == 1)
            {
                matrix[currentChannel, 0] = vol;
            }
            else
            {
                matrix[currentChannel, 0] = vol;
                matrix[currentChannel + 1, 1] = vol;
            }
            return matrix;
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

        private void downmixAndEncode_Click(object sender, EventArgs e)
        {
            MessageBox.Show("This tool will accept any number of Xbox 360 CON files, will extract the mogg file, will downmix the drum tracks in the mogg file to stereo to ensure you have a maximum of 16 total channels, will reencode the mogg file using quality 3 to remove stuttering and other issues in game, will modify the songs.dta file to reflect the changes to the mogg file, will modify the MIDI file to reflect the correct drum mix events, and will repackage the CON files for you. You then should feed these edited CON files to Onyx Music Game Toolkit to create PKG files that you can play on your PS3. Good luck!", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            var ofd = new FolderPicker
            {
                Title = "Select the folder where your CON files are",
                InputPath = Environment.CurrentDirectory,
            };            
            if (ofd.ShowDialog(IntPtr.Zero) != true || string.IsNullOrEmpty(ofd.ResultPath)) return;
            fixFolder = ofd.ResultPath;

            conFiles = new List<string>();
            var inFiles = Directory.GetFiles(fixFolder);
            foreach (var file in inFiles)
            {
                if (VariousFunctions.ReadFileType(file) == XboxFileType.STFS)
                {
                    conFiles.Add(file);
                }
            }
            Log("");
            Log("Found " + conFiles.Count + " CON " + (conFiles.Count == 1 ? "file" : "files"));
            fixCounter = 0;
            fixSuccess = 0;

            EnableDisable(false);
            backgroundWorker3.RunWorkerAsync();             
        }

        private bool FixCONForPS3(string folderPath, string conFilePath)
        {
            this.internalName = "";
            SongName = "";
            SongArtist = "";
            bool editedMogg = false;

            try
            {
                if (VariousFunctions.ReadFileType(conFilePath) != XboxFileType.STFS) return false;
                uint TitleID;
                var con = new STFSPackage(conFilePath);
                if (con.ParseSuccess)
                {
                    TitleID = con.Header.TitleID;
                }
                else
                {
                    TitleID = 0;
                }
                con.CloseIO();
                try
                {                    
                    Parser.ExtractDTA(conFilePath);
                    Parser.ReadDTA(Parser.DTA);
                    if (Parser.Songs.Count > 1)
                    {
                        Log("File " + Path.GetFileName(conFilePath) + " is a pack, try dePACKing first, skipping...");
                        return false;
                    }
                    if (!Parser.Songs.Any())
                    {
                        Log("There was an error loading the songs.dta file, skipping this file...");
                        return false;
                    }
                    if (loadDTA(TitleID))
                    {
                        Log("Loaded songs.dta file for song '" + SongArtist + " - " + SongName + "' successfully");
                        var scenario = "";
                        if (Parser.Songs[0].ChannelsTotal <= 12)
                        {
                            scenario = "Scenario 1";
                        }
                        else if (Parser.Songs[0].ChannelsTotal > 12 & Parser.Songs[0].ChannelsTotal <= 16)
                        {
                            scenario = "Scenario 2";
                        }
                        else
                        {
                            scenario = "Scenario 3";
                        }
                        Log("Song has " + Parser.Songs[0].ChannelsTotal + " audio channels: " + scenario);
                    }
                    else
                    {
                        return false;
                    }
                }
                catch { }
            }
            catch { }
            //make a backup before editing the CON just in case
            var backup = conFilePath + "_backup";
            Tools.DeleteFile(backup);
            File.Copy(conFilePath, backup);
            var xCON = new STFSPackage(conFilePath);
            if (!xCON.ParseSuccess)
            {
                Log("Couldn't parse file " + Path.GetFileName(conFilePath) + " ... skipping");
                xCON.CloseIO();
                return false;
            }
            var internalName = Parser.Songs[0].InternalName;
            var xMogg = xCON.GetFile("songs/" + internalName + "/" + internalName + ".mogg");
            if (xMogg == null)
            {
                Log("Couldn't find mogg file inside " + Path.GetFileName(conFilePath) + " ... skipping");
                xCON.CloseIO();
                return false;
            }
            var mogg = folderPath + "\\" + internalName + ".mogg";
            Tools.DeleteFile(mogg);
            if (backgroundWorker2.CancellationPending)
            {
                xCON.CloseIO();
                return false;
            }
            xMogg.ExtractToFile(mogg);
            if (!File.Exists(mogg))
            {
                Log("Couldn't extract mogg file from " + Path.GetFileName(conFilePath) + " ... skipping");
                xCON.CloseIO();
                return false;
            }

            var xDTA = xCON.GetFile("songs/songs.dta");
            var xMIDI = xCON.GetFile("songs/" + internalName + "/" + internalName + ".mid");
            string dta = "";            
            string midi = "";

            if (xDTA == null)
            {
                Log("Couldn't find songs.dta file inside " + Path.GetFileName(conFilePath) + " ... skipping");
                xCON.CloseIO();
                return false;
            }
            dta = folderPath + "\\songs.dta";
            Tools.DeleteFile(dta);
            xDTA.ExtractToFile(dta);
            if (!File.Exists(dta))
            {
                Log("Couldn't extract songs.dta file from " + Path.GetFileName(conFilePath) + " ... skipping");
                xCON.CloseIO();
                Tools.DeleteFile(mogg);
                return false;
            }

            if (Parser.Songs[0].ChannelsTotal > 16 || !isLinosSpecial)
            {               
                if (xMIDI == null)
                {
                    Log("Couldn't find MIDI file inside " + Path.GetFileName(conFilePath) + " ... skipping");
                    xCON.CloseIO();
                    return false;
                }
                midi = folderPath + "\\" + internalName + ".mid";
                Tools.DeleteFile(midi);
                if (backgroundWorker2.CancellationPending)
                {
                    xCON.CloseIO();
                    return false;
                }
                xMIDI.ExtractToFile(midi);
                if (!File.Exists(midi))
                {
                    Log("Couldn't extract MIDI file from " + Path.GetFileName(conFilePath) + " ... skipping");
                    xCON.CloseIO();
                    return false;
                }

                if (Parser.Songs[0].ChannelsDrums > 2)
                {
                    Log("Song has " + Parser.Songs[0].ChannelsDrums + " drum channels, will try to downmix");
                }

                Log("Reading mogg file...");                
                var dec = nautilus3.DecM(File.ReadAllBytes(mogg), false, false, DecryptMode.ToMemory);
                if (!dec)
                {
                    Log("This mogg file is encrypted and I can't work with it");
                    xCON.CloseIO();
                    Tools.DeleteFile(dta);
                    Tools.DeleteFile(mogg);
                    Tools.DeleteFile(midi);
                    return false;
                }
                Log("Read mogg file successfully, will attempt to auto downmix");

                var channels = 0;
                if (Parser.Songs[0].ChannelsDrums > 0)
                {
                    channels = 2;
                }
                channels += Parser.Songs[0].ChannelsBass;
                channels += Parser.Songs[0].ChannelsGuitar;
                channels += Parser.Songs[0].ChannelsVocals;
                channels += Parser.Songs[0].ChannelsKeys;
                var backing = Parser.Songs[0].ChannelsTotal - Parser.Songs[0].ChannelsDrums - Parser.Songs[0].ChannelsBass - Parser.Songs[0].ChannelsGuitar - Parser.Songs[0].ChannelsVocals - Parser.Songs[0].ChannelsKeys - Parser.Songs[0].ChannelsCrowd;
                channels += backing;
                channels += Parser.Songs[0].ChannelsCrowd;

                Control.CheckForIllegalCrossThreadCalls = false;
                var splitter = new MoggSplitter();
                var downmixed = splitter.DoMoggDownmix(nautilus3, Parser, mogg, channels, false);
                if (downmixed)
                {
                    Log("Downmixed mogg file to ogg file successfully");
                }
                else
                {
                    Log("Failed to downmix mogg file to ogg file");
                    xCON.CloseIO();
                    Tools.DeleteFile(dta);
                    Tools.DeleteFile(mogg);
                    Tools.DeleteFile(midi);
                    return false;
                }                
                var ogg = mogg.Replace(".mogg", ".ogg");
                Log("Adding mogg header to ogg file...");
                if (Tools.MakeMogg(ogg, mogg))
                {
                    Log("Success");
                    Tools.DeleteFile(ogg);
                }
                else
                {
                    Log("Failed");
                    xCON.CloseIO();
                    Tools.DeleteFile(dta);
                    Tools.DeleteFile(mogg);
                    Tools.DeleteFile(midi);
                    return false;
                }
                Log("Encrypting mogg file (required for PS3 use)");
                if (nautilus3.EncM(File.ReadAllBytes(mogg), mogg))
                {
                    Log("Success");
                }
                else
                {
                    Log("Failed");
                    xCON.CloseIO();
                    Tools.DeleteFile(mogg);
                    Tools.DeleteFile(dta);
                    Tools.DeleteFile(midi);
                    return false;
                }
                Log("Downmixed mogg file from " + Parser.Songs[0].ChannelsTotal + " channels to " + channels + " channels");
                Log("Encoded using ogg quality 3");
                editedMogg = true;

                Log("Editing DTA file to reflect changes to mogg file");

                var drumsDiff = Parser.Songs[0].ChannelsDrums - 2;
                var pans = "-1.0 1.0 ";
                var vols = "";
                var cores = "";
                var track_count = "2 ";
                for (var i = 0; i < channels; i++)
                {
                    vols += "0.0 ";
                    cores += "-1 ";
                }
                if (Parser.Songs[0].ChannelsBass > 0)
                {
                    pans += Parser.Songs[0].ChannelsBass == 1 ? "0.0 " : "-1.0 1.0 ";
                }
                track_count += Parser.Songs[0].ChannelsBass.ToString() + " ";
                if (Parser.Songs[0].ChannelsGuitar > 0)
                {
                    pans += Parser.Songs[0].ChannelsGuitar == 1 ? "0.0 " : "-1.0 1.0 ";
                }
                track_count += Parser.Songs[0].ChannelsGuitar.ToString() + " ";
                if (Parser.Songs[0].ChannelsVocals > 0)
                {
                    pans += Parser.Songs[0].ChannelsVocals == 1 ? "0.0 " : "-1.0 1.0 ";
                }
                track_count += Parser.Songs[0].ChannelsVocals.ToString() + " ";
                if (Parser.Songs[0].ChannelsKeys > 0)
                {
                    pans += Parser.Songs[0].ChannelsKeys == 1 ? "0.0 " : "-1.0 1.0 ";
                }
                track_count += Parser.Songs[0].ChannelsKeys.ToString() + " ";
                if (backing > 0)
                {
                    pans += backing == 1 ? "0.0 " : "-1.0 1.0 ";
                }
                track_count += backing.ToString() + " ";
                if (Parser.Songs[0].ChannelsCrowd > 0)
                {
                    pans += Parser.Songs[0].ChannelsCrowd == 1 ? "0.0 " : "-1.0 1.0 ";
                    track_count += Parser.Songs[0].ChannelsCrowd.ToString() + " ";
                }
                var didDrums = false;
                var didBass = false;
                var didGuitar = false;
                var didVocals = false;
                var didKeys = false;
                var pastRank = false;
                var finalDTA = dta.Replace("songs.dta", "_final_songs.dta");
                var encoding = Parser.DetectEncoding(dta);
                var sr = new StreamReader(dta, encoding);
                var sw = new StreamWriter(finalDTA, false, new UTF8Encoding(false, false));
                try
                {
                    while (sr.Peek() >= 0)
                    {
                        var line = sr.ReadLine();
                        if (line.Contains("'rank'"))
                        {
                            pastRank = true;
                        }
                        if (line.Contains("crowd_channels"))
                        {
                            line = "     (crowd_channels " + (Parser.Songs[0].ChannelsCrowd == 1 ? (Parser.Songs[0].ChannelsCrowdStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsCrowdStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsCrowdStart - drumsDiff + 1).ToString()) + ")";
                        }
                        if (line.Contains("'tracks_count'"))
                        {
                            sw.WriteLine(line);
                            sr.ReadLine();
                            sw.WriteLine("         (" + track_count.TrimEnd() + ")");
                            continue;
                        }
                        if (line.Contains("pans") && !line.Contains("'pans'"))
                        {
                            line = "     (pans        (" + pans.TrimEnd() + "))";
                        }
                        else if (line.Contains("'pans'"))
                        {
                            sw.WriteLine(line);
                            sr.ReadLine();
                            sw.WriteLine("         (" + pans.TrimEnd() + ")");
                            continue;
                        }                        
                        if (line.Contains("vols") && !line.Contains("'vols'"))
                        {
                            line = "     (vols        (" + vols.TrimEnd() + "))";
                        }
                        else if (line.Contains("'vols'"))
                        {
                            sw.WriteLine(line);
                            sr.ReadLine();
                            sw.WriteLine("         (" + vols.TrimEnd() + ")");
                            continue;
                        }
                        if (line.Contains("cores") && !line.Contains("'cores'"))
                        {
                            line = "     (cores        (" + cores.TrimEnd() + "))";
                        }
                        else if (line.Contains("'cores'"))
                        {
                            sw.WriteLine(line);
                            sr.ReadLine();
                            sw.WriteLine("         (" + cores.TrimEnd() + ")");
                            continue;
                        }
                        if (line.Contains("(drum") && !didDrums && !pastRank)
                        {
                            line = "         ((drum (0 1))";
                            didDrums = true;
                        }
                        else if (line.Contains("'drum'") && !didDrums && !pastRank)
                        {
                            sw.WriteLine(line);
                            sr.ReadLine();
                            line = "               (0 1)";
                            didDrums = true;
                        }
                        if (line.Contains("(bass") && !didBass && !pastRank)
                        {
                            line = "         (bass " + (Parser.Songs[0].ChannelsBass == 1 ? (Parser.Songs[0].ChannelsBassStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsBassStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsBassStart - drumsDiff + 1).ToString()) + ")";
                            didBass = true;
                        }
                        else if (line.Contains("'bass'") && !didBass && !pastRank)
                        {
                            if (!line.Contains(")"))
                            {
                                sw.WriteLine(line);
                                sr.ReadLine();
                                line = "               (" + (Parser.Songs[0].ChannelsBass == 1 ? (Parser.Songs[0].ChannelsBassStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsBassStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsBassStart - drumsDiff + 1).ToString()) + ")";
                            }
                            else
                            {
                                line = "               ('bass' " + (Parser.Songs[0].ChannelsBass == 1 ? (Parser.Songs[0].ChannelsBassStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsBassStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsBassStart - drumsDiff + 1).ToString()) + ")";
                            }
                            didBass = true;
                        }
                        if (line.Contains("(guitar") && !didGuitar && !pastRank)
                        {
                            line = "         (guitar " + (Parser.Songs[0].ChannelsGuitar == 1 ? (Parser.Songs[0].ChannelsGuitarStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsGuitarStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsGuitarStart - drumsDiff + 1).ToString()) + ")";
                            didGuitar = true;
                        }
                        else if (line.Contains("'guitar'") && !didGuitar && !pastRank)
                        {
                            if (!line.Contains(")"))
                            {
                                sw.WriteLine(line);
                                sr.ReadLine();
                                line = "               (" + (Parser.Songs[0].ChannelsGuitar == 1 ? (Parser.Songs[0].ChannelsGuitarStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsGuitarStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsGuitarStart - drumsDiff + 1).ToString()) + ")";
                            }
                            else
                            {
                                line = "               ('guitar' " + (Parser.Songs[0].ChannelsGuitar == 1 ? (Parser.Songs[0].ChannelsGuitarStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsGuitarStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsGuitarStart - drumsDiff + 1).ToString()) + ")";

                            }
                            didGuitar = true;
                        }
                        if (line.Contains("(vocals") && !didVocals && !pastRank)
                        {
                            line = "         (vocals " + (Parser.Songs[0].ChannelsVocals == 1 ? (Parser.Songs[0].ChannelsVocalsStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsVocalsStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsVocalsStart - drumsDiff + 1).ToString()) + ")";
                            didVocals = true;
                        }
                        else if (line.Contains("'vocals'") && !didVocals && !pastRank)
                        {
                            if (!line.Contains(")"))
                            {
                                sw.WriteLine(line);
                                sr.ReadLine();
                                line = "               (" + (Parser.Songs[0].ChannelsVocals == 1 ? (Parser.Songs[0].ChannelsVocalsStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsVocalsStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsVocalsStart - drumsDiff + 1).ToString()) + ")";
                            }
                            else
                            {
                                line = "               ('vocals' " + (Parser.Songs[0].ChannelsVocals == 1 ? (Parser.Songs[0].ChannelsVocalsStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsVocalsStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsVocalsStart - drumsDiff + 1).ToString()) + ")";

                            }
                            didVocals = true;
                        }
                        if (line.Contains("(keys") && !didKeys && !pastRank)
                        {
                            line = "         (keys " + (Parser.Songs[0].ChannelsKeys == 1 ? (Parser.Songs[0].ChannelsKeysStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsKeysStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsKeysStart - drumsDiff + 1).ToString()) + ")";
                            didKeys = true;
                        }
                        else if (line.Contains("'keys'") && !didKeys && !pastRank)
                        {
                            if (!line.Contains(")"))
                            {
                                sw.WriteLine(line);
                                sr.ReadLine();
                                line = "               (" + (Parser.Songs[0].ChannelsKeys == 1 ? (Parser.Songs[0].ChannelsKeysStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsKeysStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsKeysStart - drumsDiff + 1).ToString()) + ")";
                            }
                            else
                            {
                                line = "               ('keys' " + (Parser.Songs[0].ChannelsKeys == 1 ? (Parser.Songs[0].ChannelsKeysStart - drumsDiff).ToString() : (Parser.Songs[0].ChannelsKeysStart - drumsDiff).ToString() + " " + (Parser.Songs[0].ChannelsKeysStart - drumsDiff + 1).ToString()) + ")";
                            }
                            didKeys = true;
                        }
                        sw.WriteLine(line);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error processing DTA file:\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                sr.Dispose();
                sw.Dispose();
                Tools.MoveFile(finalDTA, dta);
                Log("Done");

                Log("Editing MIDI file to reflect changes to drum tracks");
                var mid = Tools.NemoLoadMIDI(midi);
                if (mid == null)
                {
                    Log("Failed to read the MIDI file, skipping this file...");
                    Tools.DeleteFile(mogg);
                    Tools.DeleteFile(dta);
                    Tools.DeleteFile(midi);
                    xCON.CloseIO();
                    return false;
                }

                var to_remove = new List<MidiEvent>();
                var to_add = new List<MidiEvent>();

                for (var i = 0; i < mid.Events.Tracks; i++)
                {
                    var track = mid.Events[i][0].ToString();
                    if (!track.Contains("PART DRUMS")) continue;

                    foreach (var drum_events in mid.Events[i])
                    {
                        if (drum_events.CommandCode == MidiCommandCode.MetaEvent && drum_events.ToString().Contains("[mix") && drum_events.ToString().Contains("drums"))
                        {
                            var drum_event = (TextEvent)drum_events;
                            var disco = "";
                            if (drum_event.Text.Contains("d]"))//disco flip
                            {
                                disco = "d";
                            }
                            if (drum_event.Text.Contains("[mix 0 drums"))
                            {
                                to_add.Add(new TextEvent("[mix 0 drums0" + disco + "]", MetaEventType.TextEvent, drum_events.AbsoluteTime));
                            }
                            else if (drum_event.Text.Contains("[mix 1 drums"))
                            {
                                to_add.Add(new TextEvent("[mix 1 drums0" + disco + "]", MetaEventType.TextEvent, drum_events.AbsoluteTime));
                            }
                            else if (drum_event.Text.Contains("[mix 2 drums"))
                            {
                                to_add.Add(new TextEvent("[mix 2 drums0" + disco + "]", MetaEventType.TextEvent, drum_events.AbsoluteTime));
                            }
                            else if (drum_event.Text.Contains("[mix 3 drums"))
                            {
                                to_add.Add(new TextEvent("[mix 3 drums0" + disco + "]", MetaEventType.TextEvent, drum_events.AbsoluteTime));
                            }
                            to_remove.Add(drum_events);
                        }
                    }
                    foreach (var remove in to_remove)
                    {
                        mid.Events[i].Remove(remove);
                    }
                    foreach (var add in to_add)
                    {
                        mid.Events[i].Add(add);
                    }
                }
                try
                {
                    MidiFile.Export(midi, mid.Events);
                }
                catch (Exception ex)
                {
                    Log("Error editing MIDI file:");
                    Log(ex.Message);
                    Log("Skipping this file...");
                    Tools.DeleteFile(mogg);
                    Tools.DeleteFile(dta);
                    Tools.DeleteFile(midi);
                    xCON.CloseIO();
                    return false;
                }
                Log("Done");
            }
            else if ((Parser.Songs[0].ChannelsTotal > 12 & Parser.Songs[0].ChannelsTotal <= 16) && isLinosSpecial)
            {
                Log("Will attempt to re-encode mogg file using quality 3");
                if (!Splitter.ReEncodeMogg(Parser.Songs[0], mogg, 3))
                {
                    Log("Failed to re-encode mogg file, skipping this file...");
                    Tools.DeleteFile(mogg);
                    Tools.DeleteFile(dta);
                    Tools.DeleteFile(midi);
                    xCON.CloseIO();
                    return false;
                }
                Log("Mogg file re-encoded successfully");
                editedMogg = true;
            }
            else if (Parser.Songs[0].ChannelsTotal <= 12 && isLinosSpecial)
            {
                if (!CheckApplyPS3MoggPatch(mogg, true))
                {
                    Log("Not applying PS3 Mogg Patch...");
                    editedMogg = false;
                    fixIgnore++;
                }
                else
                {
                    editedMogg = true;
                }
            }

            doIDReplace(dta, true);

            if (editedMogg)
            {
                Log("Repackaging CON file...");

                if (xMogg.Replace(mogg))
                {
                    Log("Repackaged mogg file successfully");
                    Tools.DeleteFile(mogg);
                }
                else
                {
                    Log("Failed to repackage mogg file, skipping this file...");
                    Tools.DeleteFile(mogg);
                    Tools.DeleteFile(dta);
                    Tools.DeleteFile(midi);
                    xCON.CloseIO();
                    return false;
                }
            }
                        
            if (xDTA.Replace(dta))
            {
                Log("Repackaged songs.dta file successfully");
                Tools.DeleteFile(dta);
            }
            else
            {
                Log("Failed to repackage songs.dta file, skipping this file...");
                Tools.DeleteFile(dta);
                Tools.DeleteFile(midi);
                xCON.CloseIO();
                return false;
            }

            if (Parser.Songs[0].ChannelsTotal > 16 || !isLinosSpecial)
            {             
                if (xMIDI.Replace(midi))
                {
                    Log("Repackaged MIDI file successfully");
                    Tools.DeleteFile(midi);
                }
                else
                {
                    Log("Failed to repackage MIDI file, skipping this file...");
                    Tools.DeleteFile(midi);
                    xCON.CloseIO();
                    return false;
                }
            }

            Log("Finished repackaging CON file, signing...");
            xCON.Header.ThisType = PackageType.SavedGame;
            xCON.Header.MakeAnonymous();
            var signature = new RSAParams(Application.StartupPath + "\\bin\\KV.bin");
            xCON.RebuildPackage(signature);
            xCON.FlushPackage(signature);
            xCON.CloseIO();
            Tools.DeleteFile(mogg);
            Tools.DeleteFile(dta);
            Tools.DeleteFile(midi);
            var bOK = Tools.UnlockCON(conFilePath);
            if (bOK)
            {
                bOK = Tools.SignCON(conFilePath);
            }
            if (bOK)
            {
                Log("Success");
                Tools.DeleteFile(backup);
                return true;
            }
            else
            {
                Log("Failed");
                Log("Backup file can be found at: " + backup);
                Tools.DeleteFile(conFilePath);
                return false ;
            }       
    }
        private void pkgToCON_Click(object sender, EventArgs e)
        {
            MessageBox.Show("This will batch decrypt, extract and convert PS3 PKG files to usable Xbox 360 CON files for use with Rock Band 3", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            var ofd = new FolderPicker
            {
                InputPath = Environment.CurrentDirectory,
                Title = "Select the folder where your PKG files are",
            };            
            if (ofd.ShowDialog(IntPtr.Zero) != true || string.IsNullOrEmpty(ofd.ResultPath)) return;
            var folder = ofd.ResultPath;

            var pkgFiles = new List<string>();
            var inFiles = Directory.GetFiles(folder);
            foreach (var file in inFiles.Where(pkg => Path.GetExtension(pkg) == ".pkg"))
            {
                pkgFiles.Add(file);
            }
            ExtractPKGFiles(pkgFiles, folder);
        }

        private void ExtractPKGFiles(List<string> pkgFiles, string folder)
        {
            Log("");
            Log("Found " + pkgFiles.Count + " PKG files");
            var counter = 0;
            var success = 0;

            List<string> folders = new List<string>();
            List<string> klics = new List<string>();

            foreach (var pkg in pkgFiles)
            {
                var shortPath = Path.GetFileNameWithoutExtension(pkg).Replace(" ", "").Replace("-", "").Replace("_", "").Trim();
                if (shortPath.Length > 10) //to avoid very lengthy PKG file names, which can cause issues with long paths on Windows
                {
                    shortPath = shortPath.Substring(0, 10) + "_ex";
                }
                var outFolder = folder + shortPath;
                Tools.DeleteFolder(outFolder, true);
                Log("Extracting PKG file '" + Path.GetFileName(pkg) + "'");
                counter++;
                if (!Tools.ExtractPS3PKG(pkg, outFolder))
                {
                    Log("Failed");
                    continue;
                }
                Log("Success");
                success++;
                folders.Add(outFolder);
            }
            Log("Extracted " + success + " PKG files out of " + counter + " files attempted");
            ProcessPS3Folders(folders, klics, true, true);
        }

        private void ProcessPS3Folders(List<string> folders, List<string> klics = null, bool isPKG = false, bool cleanUp = false)
        {
            var counter = 0;
            var success = 0;

            foreach (var outFolder in folders)
            {
                counter++;
                Log("Converting PKG file #" + counter);
                var DTA = Directory.GetFiles(outFolder, "songs.dta", SearchOption.AllDirectories);
                if (DTA.Count() == 0)
                {
                    Log("No songs.dta file found, skipping...");
                    continue;
                }
                Log("Found songs.dta file");
                Parser.ReadDTA(File.ReadAllBytes(DTA[0]));
                for (var i = 0; i < Parser.Songs.Count; i++)
                {                    
                    var newDTA = DTA[0].Replace(".dta", i + ".dta");
                    if (Parser.Songs.Count > 0)
                    {                        
                        var sw = new StreamWriter(newDTA, false);
                        foreach (var line in Parser.Songs[i].DTALines)
                        {
                            sw.WriteLine(line);
                        }
                        sw.Close();
                    }
                    Log("Song #" + (i + 1) + " is '" + Parser.Songs[i].Artist + " - " + Parser.Songs[i].Name + "'");
                    var internalName = Parser.Songs[i].InternalName;
                    var EDAT = Directory.GetFiles(outFolder, internalName + ".mid.edat", SearchOption.AllDirectories);
                    if (EDAT.Count() == 0)
                    {
                        Log("No .mid.edat file found, skipping...");
                        continue;
                    }
                    Log("Found .mid.edat file");
                    var MIDI = EDAT[0].Replace(".mid.edat", ".mid");
                    var PNG_PS3 = Directory.GetFiles(outFolder, internalName + "_keep.png_ps3", SearchOption.AllDirectories);
                    if (PNG_PS3.Count() == 0)
                    {
                        Log("No .png_ps3 file found, skipping...");
                        continue;
                    }
                    Log("Found .png_ps3 file");
                    if (!Tools.ConvertPS3toXbox(PNG_PS3[0], PNG_PS3[0], false))
                    {
                        Log("Failed to convert .png_ps3 to .png_xbox, skipping...");
                        continue;
                    }
                    var PNG_XBOX = PNG_PS3[0].Replace(".png_ps3", ".png_xbox");
                    if (File.Exists(PNG_XBOX))
                    {
                        Log("Converted .png_ps3 file to .png_xbox successfully");
                    }
                    var MILO_PS3 = Directory.GetFiles(outFolder, internalName + ".milo_ps3", SearchOption.AllDirectories);
                    if (MILO_PS3.Count() == 0)
                    {
                        Log("No .milo_ps3 file found, skipping...");
                        continue;
                    }
                    var MILO_XBOX = MILO_PS3[0].Replace(".milo_ps3", ".milo_xbox");
                    Tools.DeleteFile(MILO_XBOX);
                    File.Copy(MILO_PS3[0], MILO_XBOX);
                    if (File.Exists(MILO_XBOX))
                    {
                        Log("Renamed .milo_ps3 to .milo_xbox successfully");
                    }
                    var MOGG = Directory.GetFiles(outFolder, internalName + ".mogg", SearchOption.AllDirectories);
                    if (MOGG.Count() == 0)
                    {
                        Log("No .mogg file found, skipping...");
                        continue;
                    }
                    var wasAlreadyEncrypted = nautilus3.MoggIsEncrypted(File.ReadAllBytes(MOGG[0]));
                    if (wasAlreadyEncrypted)
                    {
                        Log("Mogg is PS3 encrypted...will add PS3 encrypted Mogg to CON");
                    }

                    Log("Decrypting EDAT file");
                    if (isPKG)
                    {
                        if (!Tools.DecryptCustomEdat(EDAT[0], MIDI, klics[counter - 1]))
                        {
                            Log("Failed to decrypt EDAT file...skipping");
                            continue;
                        }
                    }
                    else
                    {
                        if (!Tools.DecryptCustomEdat(EDAT[0], MIDI))
                        {
                            Log("Failed to decrypt EDAT file...skipping");
                            continue;
                        }
                    }

                    Log("Decrypted EDAT to MIDI successfully");
                    Log("Ready to build CON file");

                    var xCON = Path.GetDirectoryName(outFolder) + "\\" + internalName + "_rb3con";
                    Tools.DeleteFile(xCON);
                    var xSession = new CreateSTFS { HeaderData = { TitleID = 0x45410914 } };
                    xSession.HeaderData.Title_Package = "Rock Band 3";
                    xSession.HeaderData.SetLanguage(Languages.English);
                    xSession.HeaderData.Publisher = "";
                    xSession.STFSType = STFSType.Type0;
                    xSession.HeaderData.ThisType = PackageType.SavedGame;
                    xSession.HeaderData.PackageImageBinary = Resources.RB3.ImageToBytes(ImageFormat.Png);
                    xSession.HeaderData.ContentImageBinary = Resources.RB3.ImageToBytes(ImageFormat.Png);
                    xSession.HeaderData.MakeAnonymous();
                    xSession.AddFolder("songs");
                    xSession.AddFolder("songs/" + internalName);
                    xSession.AddFolder("songs/" + internalName + "/gen");
                    if (!xSession.AddFile(newDTA, "songs/songs.dta"))
                    {
                        Log("ERROR: Could not add songs.dta file to CON, skipping...");
                        continue;
                    }
                    Log("Added songs.dta file to CON successfully");
                    if (!xSession.AddFile(MIDI, "songs/" + internalName + "/" + internalName + ".mid"))
                    {
                        Log("ERROR: Could not add MIDI file to CON, skipping...");
                        continue;
                    }
                    Log("Added MIDI file to CON successfully");
                    if (!xSession.AddFile(MOGG[0], "songs/" + internalName + "/" + internalName + ".mogg"))
                    {
                        Log("ERROR: Could not add mogg file to CON, skipping...");
                        continue;
                    }
                    Log("Added mogg file to CON successfully");
                    if (!xSession.AddFile(MILO_XBOX, "songs/" + internalName + "/gen/" + internalName + ".milo_xbox"))
                    {
                        Log("ERROR: Could not add *.milo_xbox file to CON, skipping...");
                        continue;
                    }
                    Log("Added *.milo_xbox file to CON successfully");
                    if (!xSession.AddFile(PNG_XBOX, "songs/" + internalName + "/gen/" + internalName + "_keep.png_xbox"))
                    {
                        Log("ERROR: Could not add album art (*.png_xbox) to CON, skipping...");
                        continue;
                    }

                    Log("Added album art (*.png_xbox) file to CON successfully");
                    var signature = new RSAParams(Application.StartupPath + "\\bin\\KV.bin");
                    Log("Finalizing CON creation");
                    try
                    {
                        xSession.HeaderData.Title_Display = Parser.Songs[i].Artist + " - " + Parser.Songs[i].Name;
                        xSession.HeaderData.Description = "Converted to CON using " + Text;
                        var xy = new STFSPackage(xSession, signature, xCON);
                        xy.CloseIO();
                    }
                    catch (Exception ex)
                    {
                        Log("Error finalizing CON creation:");
                        Log(ex.Message);
                    }
                    Log("Unlocking CON file");
                    if (Tools.UnlockCON(xCON))
                    {
                        Log("Success");
                    }
                    else
                    {
                        Log("Failed, skipping this file...");
                        Tools.DeleteFile(xCON);
                        continue;
                    }
                    Log("Signing CON file");
                    if (Tools.SignCON(xCON))
                    {
                        Log("Success");
                    }
                    else
                    {
                        Log("Failed, skipping this file...");
                        Tools.DeleteFile(xCON);
                        continue;
                    }                    
                    Log("Work completed on this file");
                    success++;
                }
                if (cleanUp)
                {
                    Log("Cleaning up working folder...");
                    Tools.DeleteFolder(outFolder, true);
                }
            }
            Log("Successfully created " + success + " Xbox 360 CON files out of " + counter + " PS3 " + (isPKG ? "PKG files" : "folders"));
        }              
                
        private void songInFolderFormat_Click(object sender, EventArgs e)
        {
            MessageBox.Show("This will TRY to convert PS3 folder files to usable Xbox 360 CON files for use with Rock Band 3", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            var ofd = new FolderPicker
            {
                InputPath = Environment.CurrentDirectory,
                Title = "Select the main folder where your PS3 folders are",
            };            
            if (ofd.ShowDialog(IntPtr.Zero) != true || string.IsNullOrEmpty(ofd.ResultPath)) return;
            var folder = ofd.ResultPath;

            var response = MessageBox.Show("Is this a collection of C3 PS3 folders or RPCS3 folders from Onyx PKG files?\nClick Yes for C3 folders\nClick No for RPCS3 folders", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (response == DialogResult.Yes)
            {
                var entries = Directory.GetDirectories(folder);
                List<string> folders = new List<string>();
                foreach (var entry in entries)
                {
                    folders.Add(entry);
                }
                ProcessPS3Folders(folders);
            }
            else
            {
                List<string> folders = new List<string>();
                List<string> klics = new List<string>();

                var entries = Directory.GetDirectories(folder);
                foreach (var entry in entries)
                {
                    folders.Add(entry);                                       
                    var folder_value = Path.GetFileName(entry);
                    var unhashed_klic = "Ih38rtW1ng3r" + folder_value + "10025250";
                    var klic = Tools.CreateMD5(unhashed_klic);
                    klics.Add(klic);
                }
                ProcessPS3Folders(folders, klics, true, false);                
            }            
        }

        private void patchMoggForPS3UseToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var ofd = new OpenFileDialog
            {
                Filter = "MOGG Audio File (*.mogg)|*.mogg",
                InitialDirectory = Environment.CurrentDirectory,
                Title = "Select mogg file to patch",
                Multiselect = false
            };
            if (ofd.ShowDialog() != DialogResult.OK) return;
            if (!File.Exists(ofd.FileName)) return;
            CheckApplyPS3MoggPatch(ofd.FileName, false);
        }

        private bool CheckApplyPS3MoggPatch(string inMogg, bool log)
        {
            if (nautilus3.MoggIsObfuscated(File.ReadAllBytes(inMogg)))
            {
                //deobfuscate silently
                var mogg = nautilus3.DeObfM(File.ReadAllBytes(inMogg));
                File.WriteAllBytes(inMogg, mogg);
            }
            var encrypted = nautilus3.MoggIsEncrypted(File.ReadAllBytes(inMogg));
            if (!encrypted)
            {
                if (log)
                {
                    Log("That mogg file is not encrypted, will encrypt (automatically applies PS3 patch)");
                }
                else
                {
                    MessageBox.Show("That mogg file is not encrypted, will encrypt (automatically applies PS3 patch)", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
                nautilus3.EncM(File.ReadAllBytes(inMogg), inMogg);
                return true;
            }
            var patched = nautilus3.MoggIsAlreadyPatched(File.ReadAllBytes(inMogg));
            if (patched)
            {
                if (log)
                {
                    Log("That mogg file was already patched, no need to patch it again");
                }
                else
                {
                    MessageBox.Show("That mogg file was already patched, no need to patch it again", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return true;
            }
            
            //only patch 0x0C and 0x0D moggs
            var encByte = new int();
            using (var fs = File.OpenRead(inMogg))
            {
                using (var br = new BinaryReader(fs))
                {
                    encByte = br.ReadInt32();
                    fs.Close();
                    br.Close();
                }
            }
            if (encByte == 0x0C || encByte == 0x0D)
            {
                var success = nautilus3.PatchMoggForPS3Use(inMogg);
                if (success)
                {
                    if (log)
                    {
                        Log("Patched mogg file successfully");
                    }
                    else
                    {
                        MessageBox.Show("Patched mogg file successfully", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return true;
                }
                else
                {
                    if (log)
                    {
                        Log("Failed to patch mogg file");
                    }
                    else
                    {
                        MessageBox.Show("Failed to patch mogg file", Text, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    }
                    return false;
                }
            }
            else
            {
                if (log)
                {
                    Log("No need to patch that mogg file");
                }
                else
                {
                    MessageBox.Show("No need to patch that mogg file", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return false;
            }            
        }

        private void pS3Fixer_Click(object sender, EventArgs e)
        {
            MessageBox.Show("\"The Linos Special\"\n\nThis tool will check for the total amount of audio channels and do the following:\n\nScenario 1: If equal to or less than 12 channels, will only apply the PS3 mogg patch (if necessary)\n\nScenario 2: If over 12 channels but less than or equal to 16 channels, will re-encode the mogg with quality 3 and apply the PS3 mogg patch (if necessary)\n\nScenario 3: If more than 16 channels will downmix the drums, will re-encode the mogg with quality 3 and apply the PS3 mogg patch (if necessary)\n\nAs requested, it will now also fix alphanumeric and default song_ids under all scenarios", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            var ofd = new FolderPicker
            {
                Title = "Select the folder where your CON files are",
                InputPath = Environment.CurrentDirectory,
            };
            if (ofd.ShowDialog(IntPtr.Zero) != true || string.IsNullOrEmpty(ofd.ResultPath)) return;
            fixFolder = ofd.ResultPath;
            
            conFiles = new List<string>(); //reset to avoid issues if this is ran multiple times
            var inFiles = Directory.GetFiles(fixFolder);
            foreach (var file in inFiles)
            {
                if (VariousFunctions.ReadFileType(file) == XboxFileType.STFS)
                {
                    conFiles.Add(file);
                }
            }
            Log("");
            Log("Found " + conFiles.Count + " CON " + (conFiles.Count == 1 ? "file" : "files"));
                        
            fixCounter = 0;
            fixSuccess = 0;
            fixIgnore = 0;

            EnableDisable(false);
            startTime = DateTime.Now;
            backgroundWorker2.RunWorkerAsync();            
        }

        private void backgroundWorker2_DoWork(object sender, System.ComponentModel.DoWorkEventArgs e)
        {
            isLinosSpecial = true;
            foreach (var CON in conFiles.Where(File.Exists).TakeWhile(file => !backgroundWorker2.CancellationPending))
            {
                fixCounter++;
                if (FixCONForPS3(fixFolder, CON))
                {
                    fixSuccess++;
                }
            }
        }

        private void backgroundWorker2_RunWorkerCompleted(object sender, System.ComponentModel.RunWorkerCompletedEventArgs e)
        {
            endTime = DateTime.Now;
            EnableDisable(true);
            Log("Successfully processed " + fixSuccess + (fixSuccess == 1 ? " file" : " files") + " out of " + fixCounter + (fixCounter == 1 ? " file" : " files") + " attempted");
            if (!isLinosSpecial)
            {
                Log("Ignored " + fixIgnore + " CON " + (fixIgnore == 1 ? "file" : "files") + " that didn't need fixing");
            }
            var timeDiff = endTime - startTime;
            Log("Process took " + timeDiff.Minutes + (timeDiff.Minutes == 1 ? " minute" : " minutes") + " and " + (timeDiff.Minutes == 0 && timeDiff.Seconds == 0 ? "1 second" : timeDiff.Seconds + " seconds"));
            Log("Done");
        }

        private void backgroundWorker3_DoWork(object sender, System.ComponentModel.DoWorkEventArgs e)
        {
            isLinosSpecial = false;
            foreach (var CON in conFiles.Where(File.Exists).TakeWhile(file => !backgroundWorker3.CancellationPending))
            {
                fixCounter++;
                if (FixCONForPS3(fixFolder, CON))
                {
                    fixSuccess++;
                }
            }            
        }

        private void backgroundWorker3_RunWorkerCompleted(object sender, System.ComponentModel.RunWorkerCompletedEventArgs e)
        {
            EnableDisable(true);
            Log("Successfully downmixed " + fixSuccess + (fixSuccess == 1 ? " file" : " files") + " out of " + fixCounter + (fixCounter == 1 ?  " file" : " files") + " attempted");
        }

        private void picOnyx_MouseClick(object sender, MouseEventArgs e)
        {
            doOnyxMessage();
        }

        private void doOnyxMessage()
        {
            Process.Start("https://github.com/mtolly/onyxite-customs/releases");
        }

        private void btnOnyx_Click(object sender, EventArgs e)
        {
            doOnyxMessage();
        }

        private void backgroundWorker4_DoWork(object sender, System.ComponentModel.DoWorkEventArgs e)
        {
            foreach (var loopingSong in conFiles)
            {
                fixCounter++;
                Log("");
                Log("Beginning process to fix looping file '" + Path.GetFileName(loopingSong) + "'");
                Log("Please be patient, this will take a while");

                var splitter = new MoggSplitter();
                var path = Path.GetTempPath();

                if (!splitter.SplitMogg(loopingSong, path, "allstems", MoggSplitter.MoggSplitFormat.WAV, true))
                {
                    Log("Failed to separate the audio stems, can't proceed");                    
                    continue;
                }
                var oggs = Directory.GetFiles(path, "*.wav");
                if (!oggs.Any())
                {
                    Log("Failed to separate the audio stems, can't proceed");
                    continue;
                }

                Log("Split mogg file into " + oggs.Count() + " stems");

                Parser.ExtractDTA(loopingSong);
                var channels = Parser.Songs[0].ChannelsTotal;

                Log("Songs.dta file reports the mogg file should have a total of " + channels + " channels");

                Log("Initializing BASS.NET to begin rebuilding the mogg file");
                //initialize BASS.NET
                if (!Bass.BASS_Init(-1, 44100, BASSInit.BASS_DEVICE_DEFAULT, IntPtr.Zero))
                {
                    Log("Error initializing BASS.NET\n" + Bass.BASS_ErrorGetCode());
                    continue;
                }
                Bass.BASS_SetConfig(BASSConfig.BASS_CONFIG_BUFFER, BassBuffer);
                Bass.BASS_SetConfig(BASSConfig.BASS_CONFIG_UPDATEPERIOD, 50);

                BassStream = Bass.BASS_StreamCreateFile(oggs[0], 0L, File.ReadAllBytes(oggs[0]).Length, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_SAMPLE_FLOAT);

                // create a decoder for the audio file(s)
                var channel_info = Bass.BASS_ChannelGetInfo(BassStream);

                // create a mixer with same frequency rate as the input file
                BassMixer = BassMix.BASS_Mixer_StreamCreate(channel_info.freq, channels, BASSFlag.BASS_STREAM_DECODE | BASSFlag.BASS_MIXER_END);

                var folder = Path.GetDirectoryName(oggs[0]) + "\\";                
                var drums = folder + "drums.wav";
                var drums1 = folder + "drums_1.wav";
                var drums2 = folder + "drums_2.wav";
                var drums3 = folder + "drums_3.wav";
                var bass = folder + "bass.wav";
                var guitar = folder + "guitar.wav";
                var keys = folder + "keys.wav";
                var vocals = folder + "vocals.wav";
                var backing = folder + "backing.wav";
                var crowd = folder + "crowd.wav";

                if (File.Exists(drums))
                {
                    Log("Adding drums stem to audio stream");
                    AddAudioToMixer(drums, channels);
                }
                else
                {
                    var split_drums = new List<string> { drums1, drums2, drums3 };
                    foreach (var drum in split_drums.Where(File.Exists))
                    {
                        Log("Adding drums stem to audio stream");
                        AddAudioToMixer(drum, channels);
                    }
                }
                if (File.Exists(bass))
                {
                    Log("Adding bass stem to audio stream");
                    AddAudioToMixer(bass, channels);
                }
                if (File.Exists(guitar))
                {
                    Log("Adding guitar stem to audio stream");
                    AddAudioToMixer(guitar, channels);
                }               
                if (File.Exists(vocals))
                {
                    Log("Adding vocals stem to audio stream");
                    AddAudioToMixer(vocals, channels);
                }
                if (File.Exists(keys))
                {
                    Log("Adding keys stem to audio stream");
                    AddAudioToMixer(keys, channels);
                }
                if (File.Exists(backing))
                {
                    Log("Adding backing stem to audio stream");
                    AddAudioToMixer(backing, channels);
                }
                if (File.Exists(crowd))
                {
                    Log("Adding crowd stem to audio stream");
                    AddAudioToMixer(crowd, channels);
                }

                Log("Beginning encoding process");
                var ogg = Path.GetTempFileName();
                var encoder = BassEnc_Ogg.BASS_Encode_OGG_StartFile(BassMixer, "-q 3", BASSEncode.BASS_ENCODE_AUTOFREE, ogg);

                while (true)
                {
                    var buffer = new byte[20000];
                    var c = Bass.BASS_ChannelGetData(BassMixer, buffer, buffer.Length);
                    if (c <= 0) break;
                }

                BassEnc.BASS_Encode_Stop(encoder);
                Bass.BASS_Free();
                Bass.BASS_PluginFree(encoder);
                BassStream = 0;
                BassMixer = 0;
                currentChannel = 0;

                foreach (var file in oggs)
                {
                    Tools.DeleteFile(file);
                }

                if (File.Exists(ogg))
                {
                    Log("Created ogg file successfully");
                }
                else
                {
                    Log("Failed to create mogg file");
                    continue;
                }

                var mogg = Path.GetTempFileName();
                Log("Adding mogg header");
                if (!Tools.MakeMogg(ogg, mogg))
                {
                    Log("Failed to add mogg header");
                    continue;
                }
                else
                {
                    Log("Success");
                }

                Tools.DeleteFile(ogg);

                Log("Encrypting new mogg file");
                if (!nautilus3.EncM(File.ReadAllBytes(mogg), mogg))
                {
                    Log("Failed to encrypt mogg file");
                    continue;
                }
                else
                {
                    Log("Success");
                }

                Log("Replacing mogg in CON file with new one");
                var xCON = new STFSPackage(loopingSong);
                if (!xCON.ParseSuccess)
                {
                    Log("Couldn't parse file " + Path.GetFileName(loopingSong) + " ... skipping");
                    xCON.CloseIO();
                    continue;
                }
                var internalName = Parser.Songs[0].InternalName;
                var xMogg = xCON.GetFile("songs/" + internalName + "/" + internalName + ".mogg");
                if (xMogg == null)
                {
                    Log("Couldn't find mogg file inside " + Path.GetFileName(loopingSong) + " ... skipping");
                    xCON.CloseIO();
                    continue;
                }
                if (!xMogg.Replace(mogg))
                {
                    Log("Failed to replace the mogg file");
                    xCON.CloseIO();
                    continue;
                }
                
                Log("Saving modified CON file");
                xCON.Header.ThisType = PackageType.SavedGame;
                xCON.Header.MakeAnonymous();
                var signature = new RSAParams(Application.StartupPath + "\\bin\\KV.bin");
                xCON.RebuildPackage(signature);
                xCON.FlushPackage(signature);
                xCON.CloseIO();
                Tools.DeleteFile(mogg);
                var bOK = Tools.UnlockCON(loopingSong);
                if (bOK)
                {
                    bOK = Tools.SignCON(loopingSong);
                }
                if (bOK)
                {
                    Log("Success");
                    fixSuccess++;
                }
                else
                {
                    Log("Failed");                    
                }              
            }            
        }

        private void backgroundWorker4_RunWorkerCompleted(object sender, System.ComponentModel.RunWorkerCompletedEventArgs e)
        {
            endTime = DateTime.Now;
            EnableDisable(true);
            Log("Successfully processed " + fixSuccess + (fixSuccess == 1 ? " file" : " files") + " out of " + fixCounter + (fixCounter == 1 ? " file" : " files") + " attempted");
            var timeDiff = endTime - startTime;
            Log("Process took " + timeDiff.Minutes + (timeDiff.Minutes == 1 ? " minute" : " minutes") + " and " + (timeDiff.Minutes == 0 && timeDiff.Seconds == 0 ? "1 second" : timeDiff.Seconds + " seconds"));
            Log("Done");            
        }

        private void batchFixLoopingSongs_Click(object sender, EventArgs e)
        {
            var answer = MessageBox.Show("Please note that to fix the looping problem, I will have to break down and reconstruct the mogg file inside the CON file\nThis may result in very small audio quality loss but unfortunately no other method is known to fix this issue", Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
            if (answer != DialogResult.OK) return;

            var ofd = new FolderPicker
            {
                Title = "Select the folder where your CON files are",
                InputPath = Environment.CurrentDirectory,
            };            
            if (ofd.ShowDialog(IntPtr.Zero) != true || string.IsNullOrEmpty(ofd.ResultPath)) return;
            fixFolder = ofd.ResultPath;

            conFiles = new List<string>(); //reset to avoid issues if this is ran multiple times
            var inFiles = Directory.GetFiles(fixFolder);
            foreach (var file in inFiles)
            {
                if (VariousFunctions.ReadFileType(file) == XboxFileType.STFS)
                {
                    conFiles.Add(file);
                }
            }
            Log("");
            Log("Found " + conFiles.Count + " CON " + (conFiles.Count == 1 ? "file" : "files"));

            fixCounter = 0;
            fixSuccess = 0;
            fixIgnore = 0;                             

            EnableDisable(false);
            startTime = DateTime.Now;
            backgroundWorker4.RunWorkerAsync();
        }

        private void mnuToolStripSeparator_Custom_Paint(Object sender, PaintEventArgs e)
        {
            ToolStripSeparator sep = (ToolStripSeparator)sender;

            e.Graphics.FillRectangle(new SolidBrush(Color.FromName("GradientInactiveCaption")), 0, 0, sep.Width, sep.Height);

            e.Graphics.DrawLine(new Pen(Color.White), 30, sep.Height / 2, sep.Width - 4, sep.Height / 2);

        }
    }
}