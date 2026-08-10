using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ALC_LINK; //Alacakart veri analiz ve işleme kütüphanesinin eklenmesi
using static System.Net.Mime.MediaTypeNames;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.WindowsForms;
using GMap.NET.WindowsForms.Markers;
using AForge.Video;
using AForge.Video.DirectShow;

namespace ELEKTRİKARGE_İKA_
{
    public partial class Form2 : Form
    {
        private PictureBox pictureBox2;   // ✅ tank resmi için PictureBox
        private int speed = 5;             // ✅ hareket hızı
        private bool movingRight = true;   // ✅ yön bilgisi

        private Dictionary<Control, Rectangle> orijinalBoyutlar = new Dictionary<Control, Rectangle>();
        private Size orijinalFormBoyutu;

        GMapOverlay markerOverlay = new GMapOverlay("markers");
        GMapOverlay routeOverlay = new GMapOverlay("route");
        GMapOverlay polygonOverlay = new GMapOverlay("polygon");
        GMapOverlay parkurNoktaOverlay = new GMapOverlay("tikler");

        GMarkerGoogle aracMarker;
        List<PointLatLng> izNoktalari = new List<PointLatLng>();
        
        Class1 ALC_Link_Data = new Class1(); //ALC_LINK kütüphenesini kullanabilmek için nesne tanımlıyoruz. Kütüphane ile ilgili tüm işlemleri bu nesne ile yapılacaktır.
        bool Gorev_Gonderme_Durumu = false; //Görev verilerinin gönderilme durumunu belirtir. True: veriler gönderilsin, false: verileri gönderme durdur. Burada değişiklik yapmayınız. 0 olarak başlangıçta kalabilir.
        int Gonderilecek_Gorev_Sayi = 0; //Hedefte ne kadar veri göndermek istediğinizi belirt

        private FilterInfoCollection videoDevices;
        private VideoCaptureDevice videoSource;

        
        public Form2()
        {
            InitializeComponent();
            this.Resize += Form1_Resize;
            this.Load += Form2_Load;
            SetupUI();
        }

        private void SetupUI()
        {
            pictureBox2 = new PictureBox();
            pictureBox2.Image = System.Drawing.Image.FromFile("tank gif3.gif");   // 📌 dosya adını doğru yaz (tank gif3.gif ise onu yaz)
            pictureBox2.SizeMode = PictureBoxSizeMode.StretchImage;
            pictureBox2.Size = new Size(150, 90);            // boyutu
            pictureBox2.Location = new Point(0, this.ClientSize.Height - pictureBox2.Height); // formun altına koy
            this.Controls.Add(pictureBox2);
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            orijinalFormBoyutu = this.ClientSize;

            foreach (Control ctrl in this.Controls)
            {
                orijinalBoyutlar[ctrl] = ctrl.Bounds;
                ctrl.Anchor = AnchorStyles.None;  // 🔴 Anchor kapalı olmalı (kod ile büyüteceğiz)
            }

            gMap.CanDragMap = true;
            gMap.DragButton = MouseButtons.Left;
            gMap.IgnoreMarkerOnMouseWheel = false;
            gMap.MouseWheelZoomType = GMap.NET.MouseWheelZoomType.MousePositionAndCenter;
            gMap.MouseWheelZoomEnabled = true;  // 
            gMap.MapProvider = GMapProviders.GoogleMap;
            GMaps.Instance.Mode = AccessMode.ServerAndCache;
            gMap.Position = new PointLatLng(37.0855,37.3844 );
            gMap.MinZoom = 1;
            gMap.MaxZoom = 23;
            gMap.Zoom = 17;
            gMap.ShowCenter = false;
            gMap.Overlays.Add(markerOverlay);
            gMap.Overlays.Add(routeOverlay);
            gMap.Overlays.Add(polygonOverlay);
            gMap.Overlays.Add(parkurNoktaOverlay);

            // 🔹 Parkur noktalarını sen GPS Coordinates uygulamasından alacaksın
            List<PointLatLng> parkurNoktalari = new List<PointLatLng>
            {
                new PointLatLng(37.028931,37.311290),
                new PointLatLng(37.028899,37.311331),
                new PointLatLng(37.028924,37.311364),
                new PointLatLng(37.028877,37.311387),
                new PointLatLng(37.028921,37.311406),
                new PointLatLng(37.028875,37.311425),
            };

            GMapPolygon parkurPoligonu = new GMapPolygon(parkurNoktalari, "Parkur");
            parkurPoligonu.Fill = new SolidBrush(Color.FromArgb(50, Color.Green));
            parkurPoligonu.Stroke = new Pen(Color.DarkGreen, 2);
            polygonOverlay.Polygons.Add(parkurPoligonu);

            foreach (var nokta in parkurNoktalari)
            {
                GMarkerGoogle tikMarker = new GMarkerGoogle(nokta, GMarkerGoogleType.blue_pushpin);
                parkurNoktaOverlay.Markers.Add(tikMarker);
            }

            // 🔹 Araç marker
            aracMarker = new GMarkerGoogle(new PointLatLng(0,0), GMarkerGoogleType.red_small);
            markerOverlay.Markers.Add(aracMarker);

            // 🔹 Seri port ayarları
            serialPort1.PortName = "COM3"; // Değiştirmen gerekebilir
            serialPort1.BaudRate = 9600;
            serialPort1.DataReceived += serialPort1_DataReceived;

            string[] portlar = SerialPort.GetPortNames(); //Bağlı olan usb portları isteniyor.

            foreach (string port in portlar)
            {
                comboBox1.Items.Add(port);//alınan her bir port comboBox1 öğesinde görünmesi için ekleniyor.
                comboBox1.SelectedIndex = 0; //comboBox1 de gösterilecek port seçiliyor.(indis no: 0,1,2...)
            }
            videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);
            comboBoxCameras.Items.Clear();
            foreach (FilterInfo device in videoDevices)
            {
                comboBoxCameras.Items.Add(device.Name);
            }
            if (comboBoxCameras.Items.Count > 0)
            {
                comboBoxCameras.SelectedIndex = 0;
            }
            else
                MessageBox.Show("Kamera bulunamadı.");

        }

        private void Baglan_Buton_Click(object sender, EventArgs e)
        {
            if (serialPort1.IsOpen == false) //portun açık olup olmaması kontrol ediliyor
            {
                try
                {
                    serialPort1.PortName = comboBox1.Text; //seçili olan portun ataması yapılıyor.
                    serialPort1.BaudRate = 57600; //haberleşme hızı seçiliyor. (sabit değerdir.)
                    serialPort1.Open(); //Porta bağlanma işlemi gerçekleşiyor.
                    timer1.Start(); //timer1 başlatıldı.
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Seri Port Açılmadı:" + ex.Message);
                }
            } 
        }
        private void serialPort1_DataReceived(object sender, System.IO.Ports.SerialDataReceivedEventArgs e)
        {
            int bytes = (int)serialPort1.BytesToRead; //Seriporttan gelen veri uzunluğunu gösterir.
            if (bytes <= 0) bytes = 0; //hatalara karşı sınırlandırma yapılır.
            byte[] buffer = new byte[bytes]; //Seriporttan gelen verilerin kaydedilmesi için bir dizi tanımlanır.
            serialPort1.Read(buffer, 0, bytes); //Seriporttan gelen veriler okunur.

            if (bytes == 32) ALC_Link_Data.R_Datas(buffer, 0, bytes); //Gelen veriler ALC_LINK kütüphanesine gönderilir
        }

        private void Baglan_Kes_Buton_Click(object sender, EventArgs e)
        {
            if (serialPort1.IsOpen == true) serialPort1.Close(); //Seçili olan porttan kapatma işlemi gerçekleşiyor
            timer1.Stop(); //timer1 durduruldu.
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            //Enlem verisi:
            textBox1.Text = ALC_Link_Data.Lat + "";
            //Boylam verisi:
            textBox2.Text = ALC_Link_Data.Long + "";
            //Uydu Sayısı verisi:
            textBox3.Text = ALC_Link_Data.Sat + "";
            //GPS Hız verisi:
            textBox4.Text = ALC_Link_Data.GPS_Speed + "";
            //Yükseklik verisi:
            textBox5.Text = ALC_Link_Data.Alt + "";
            //Pusula verisi:
            textBox6.Text = ALC_Link_Data.Comp + "";
            //Görev Koordinat Sayısı:
            textBox7.Text = ALC_Link_Data.Mis_Num + "";
            //Yunuslama verisi:
            textBox8.Text = ALC_Link_Data.Yun + "";
            //Yatış verisi:
            textBox9.Text = ALC_Link_Data.Yat + "";
            //Voltaj verisi:
            textBox10.Text = ALC_Link_Data.Volt + "";
            //Akım verisi:
            textBox11.Text = ALC_Link_Data.Current + "";
            //GPS UTC Saat verisi:
            textBox12.Text = ALC_Link_Data.UTC_Hour + ":"+ ALC_Link_Data.UTC_Minute+":"+ALC_Link_Data.UTC_Second;

            if (double.TryParse(ALC_Link_Data.Lat.ToString(), out double lat) &&
        double.TryParse(ALC_Link_Data.Long.ToString(), out double lon))
            {
                PointLatLng konum = new PointLatLng(lat, lon);
                aracMarker.Position = konum;     // 🔴 Araç markerını yeni konuma taşı
                    

                // 🔵 Harita izi için nokta ekle
                izNoktalari.Add(konum);
                routeOverlay.Routes.Clear();
                GMapRoute rota = new GMapRoute(izNoktalari, "İz");
                rota.Stroke = new Pen(Color.Red, 2);
                routeOverlay.Routes.Add(rota);
            }
        }

        private void btnOpenCamera_Click(object sender, EventArgs e)
        {
            if (videoSource != null && videoSource.IsRunning)
            {
                videoSource.SignalToStop();
                videoSource.NewFrame -= VideoSource_NewFrame;
                videoSource = null;
            }
            int selectedIndex = comboBoxCameras.SelectedIndex;
            if (selectedIndex >= 0 && selectedIndex < videoDevices.Count)
            {
                videoSource = new VideoCaptureDevice(videoDevices[selectedIndex].MonikerString);
                videoSource.NewFrame += new NewFrameEventHandler(VideoSource_NewFrame);
                videoSource.Start();
            }
            else
            {
                MessageBox.Show("Kamera seçin.");
            }
        }

        private void VideoSource_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            Bitmap frame = (Bitmap)eventArgs.Frame.Clone();
            pictureBox1.Image = frame;
        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (videoSource != null && videoSource.IsRunning)
            {
                videoSource.SignalToStop();
            }
        }
        private void Form1_Resize(object sender, EventArgs e)
        {
            if (orijinalFormBoyutu.Width == 0 || orijinalFormBoyutu.Height == 0)
                return;

            float oranX = (float)this.ClientSize.Width / orijinalFormBoyutu.Width;
            float oranY = (float)this.ClientSize.Height / orijinalFormBoyutu.Height;

            // ✅ Tüm kontrolleri orantılı şekilde yeniden boyutlandır
            foreach (Control ctrl in this.Controls)
            {
                Rectangle orijinal = orijinalBoyutlar[ctrl];
                int yeniX = (int)(orijinal.X * oranX);
                int yeniY = (int)(orijinal.Y * oranY);
                int yeniW = (int)(orijinal.Width * oranX);
                int yeniH = (int)(orijinal.Height * oranY);

                ctrl.Bounds = new Rectangle(yeniX, yeniY, yeniW, yeniH);
            }
        }

        private void timer2_Tick(object sender, EventArgs e)
        {

            if (movingRight)
            {
                pictureBox2.Left += speed;
                if (pictureBox2.Right >= this.ClientSize.Width)
                {
                    movingRight = false;
                    pictureBox2.Image.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    pictureBox2.Refresh();
                }
            }
            else
            {
                pictureBox2.Left -= speed;
                if (pictureBox2.Left <= 0)
                {
                    movingRight = true;
                    pictureBox2.Image.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    pictureBox2.Refresh();
                }
            }
        }
       
        
    }
}
