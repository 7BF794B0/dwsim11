# Struktur dan Konfigurasi Simulasi Dinamis

#### Pengaturan Model Dinamis

Model dinamis di DWSIM dapat dikonfigurasi dengan memulai dari diagram alir yang telah diselesaikan dalam mode keadaan tunak. Selain itu, setiap Aliran Material (*Material Stream*) batas harus memiliki spesifikasi Tekanan atau Laju Alir. Dalam mode dinamis, Operasi Unit (*Unit Operation*) Katup yang terhubung ke aliran-aliran ini akan menentukan hubungan Tekanan-Laju Alir untuk sisa diagram alir, sementara blok Operasi Unit lainnya diselesaikan pada setiap langkah waktu (Gambar [1](#fig:dyn1)). Wisaya Dinamika (*Dynamics Wizard*, Bagian [Wisaya Dinamika](#sec:dynamics-wizard)) memeriksa persyaratan ini dan menyiapkan diagram alir untuk mode dinamis.



<a id="fig:dyn1"></a>
![<span id="fig:dyn1" data-label="fig:dyn1"></span>Contoh flowsheet yang valid untuk mode dinamis. Kedua aliran batas dihubungkan ke katup. Aliran masukan memiliki spesifikasi Laju Alir sedangkan aliran keluaran memiliki spesifikasi Tekanan.](images/screens60/dyn1.png)

*Gambar 1: <span id="fig:dyn1" data-label="fig:dyn1"></span>Contoh flowsheet yang valid untuk mode dinamis. Kedua aliran batas dihubungkan ke katup. Aliran masukan memiliki spesifikasi Laju Alir sedangkan aliran keluaran memiliki spesifikasi Tekanan.*



#### Wisaya Dinamika {#sec:dynamics-wizard}

**Wisaya Dinamika** (*Dynamics Wizard*) menyiapkan simulasi keadaan tunak yang telah konvergen untuk mode dinamis. Wisaya ini membaca simulasi, menemukan apa yang dibutuhkan model dinamis, mengusulkan perubahan untuk setiap temuan, dan menerapkan perubahan yang tetap Anda centang. Wisaya ini dibuka dari Dinamika \> Wisaya Dinamika (*Dynamics \> Dynamics Wizard*) dan dari kartu Simulasi Dinamis Baru (*New Dynamic Simulation*) pada layar selamat datang, dan Antarmuka Klasik serta Antarmuka Lintas Platform menampilkan wisaya yang sama. Selesaikan simulasi dalam keadaan tunak sebelum Anda membuka wisaya, karena wisaya mengambil ukuran dan koefisien alir yang disarankan dari titik operasi yang telah konvergen.

Langkah-langkahnya adalah sebagai berikut. Jika suatu langkah tidak memiliki temuan apa pun, wisaya menyembunyikannya.

- **Pemeriksaan (*Check*):** Wisaya merangkum temuan dan menampilkan nilai-nilai yang digunakannya untuk menghitung sarannya: waktu tinggal target sebuah bejana, bukaan desain sebuah katup, langkah integrasi, dan durasi simulasi (Gambar [2](#fig:dynwiz-check)). Jika Anda mengubah suatu nilai, langkah-langkah berikutnya menyarankan angka baru, dan **Pindai Ulang** (*Scan Again*) membaca simulasi lagi.

- **Separator (*Separators*):** Setiap bejana dan tangki mendapatkan ukuran, level normal, serta loop kendali yang menjaga tekanan dan levelnya (Gambar [3](#fig:dynwiz-separators)). Wisaya mengukur ruang gas bejana berdasarkan batas Souders-Brown dan ruang cairan berdasarkan waktu tinggal target pada level normal. Jika Anda mengubah orientasi, diameter, panjang, atau level, tabel menghitung ulang waktu tinggal dan beban gas. Loop tekanan menggerakkan katup pada keluaran gas, dan loop level menggerakkan katup pada keluaran cairan. Jika sebuah bejana memiliki keluaran ketiga, untuk cairan berat, bejana tersebut juga mendapatkan loop yang menjaga level antarmuka kedua cairan.

- **Katup (*Valves*):** Dalam mode dinamis, katup menghitung laju alirnya dari tekanan di kedua sisinya, sehingga setiap katup membutuhkan penurunan tekanan, koefisien alir, dan karakteristik (Gambar [4](#fig:dynwiz-valves)). Ketika penurunan tekanan pada keadaan tunak terlalu kecil untuk memberi katup otoritas atas aliran, wisaya mengusulkan penurunan tekanan desain. Untuk cairan, penurunan tekanan desain adalah nilai yang lebih besar antara 0.7 bar dan 25 % dari tekanan terukur (gauge) masukan, dan untuk gas, nilainya adalah yang lebih besar antara 0.5 bar dan 10 % dari tekanan masukan, sementara tekanan keluaran tetap sebesar setengah tekanan masukan atau lebih. Wisaya kemudian menentukan ukuran koefisien alir (Kv) agar katup melewatkan laju alir keadaan tunak pada bukaan desain, mengalihkan katup ke mode Kv, dan mengaktifkan karakteristiknya: linear pada keluaran cairan yang digerakkan oleh loop level, dan persentase sama pada katup lainnya. Ketika keluaran sebuah separator atau tangki langsung menuju produk, wisaya menyisipkan katup pada keluaran tersebut. Jika Anda mengubah tekanan, bukaan, atau Kv, tabel menghitung ulang sisanya.

- **Aliran (*Streams*):** Dalam mode dinamis, setiap aliran mempertahankan tekanannya atau laju alirnya, dan jaringan menghitung besaran yang lain. Umpan mempertahankan laju alirnya, dan unit yang dimasukinya menghitung tekanannya. Produk mempertahankan tekanannya, dan unit yang ditinggalkannya menghitung laju alirnya. Tabel mencantumkan umpan, produk, dan aliran di antaranya yang mempertahankan laju alirnya, dengan spesifikasi yang seharusnya dipertahankan oleh masing-masing aliran.

- **Holdup, Hidraulik, Kendali, dan Integrator (*Holdup, Hydraulics, Control and Integrator*):** Langkah-langkah ini mencantumkan temuan lainnya, satu per baris, dengan pengaturan dan nilai yang diusulkan wisaya. Langkah Holdup memeriksa volume reaktor, pemanas, pendingin, penukar panas, mesin, dan drum kolom terhadap laju alir yang melewatinya. Langkah Hidraulik memberi pemanas, penukar panas, pompa, dan kompresor sebuah konduktansi aliran. Langkah Kendali mencantumkan masalah pada loop kendali yang sudah ada di simulasi, dan langkah Integrator menetapkan langkah integrasi, durasi, dan variabel yang dicatat selama simulasi berjalan.

- **Ringkasan (*Summary*):** Wisaya mencantumkan perubahan yang akan diterapkannya. Jika **Jalankan uji singkat setelah menerapkan perubahan** (*Run a short test after applying the changes*) dicentang, wisaya menjalankan beberapa langkah integrasi setelah menerapkan perubahan tersebut.



<a id="fig:dynwiz-check"></a>
![<span id="fig:dynwiz-check" data-label="fig:dynwiz-check"></span>Langkah Pemeriksaan (<em>Check</em>) pada Wisaya Dinamika (<em>Dynamics Wizard</em>).](images/screens111/dynwiz_check.png)

*Gambar 2: <span id="fig:dynwiz-check" data-label="fig:dynwiz-check"></span>Langkah Pemeriksaan (<em>Check</em>) pada Wisaya Dinamika (<em>Dynamics Wizard</em>).*





<a id="fig:dynwiz-separators"></a>
![<span id="fig:dynwiz-separators" data-label="fig:dynwiz-separators"></span>Langkah Separator (<em>Separators</em>) pada Wisaya Dinamika (<em>Dynamics Wizard</em>).](images/screens111/dynwiz_separators.png)

*Gambar 3: <span id="fig:dynwiz-separators" data-label="fig:dynwiz-separators"></span>Langkah Separator (<em>Separators</em>) pada Wisaya Dinamika (<em>Dynamics Wizard</em>).*





<a id="fig:dynwiz-valves"></a>
![<span id="fig:dynwiz-valves" data-label="fig:dynwiz-valves"></span>Langkah Katup (<em>Valves</em>) pada Wisaya Dinamika (<em>Dynamics Wizard</em>).](images/screens111/dynwiz_valves.png)

*Gambar 4: <span id="fig:dynwiz-valves" data-label="fig:dynwiz-valves"></span>Langkah Katup (<em>Valves</em>) pada Wisaya Dinamika (<em>Dynamics Wizard</em>).*



Ketika Anda mengklik **Selesai** (*Finish*), wisaya menerapkan perubahan yang dicentang sesuai urutan langkah, menyelesaikan simulasi lagi dalam keadaan tunak agar simulasi dinamis dimulai dari titik operasi yang baru, lalu menjalankan uji. Langkah **Hasil** (*Result*) kemudian mencantumkan perubahan yang telah diterapkan, hasil penyelesaian keadaan tunak, dan hasil uji (Gambar [5](#fig:dynwiz-result)). Jika suatu perubahan gagal atau uji berhenti dengan galat, langkah ini menyatakannya.

Katup yang ukurannya ditentukan oleh wisaya memiliki opsi **Mode dinamis: selesaikan laju alir yang ditetapkan dengan persamaan katup lengkap** (*Dynamic mode: solve flow specs with the full valve equation*) dalam keadaan aktif, sehingga simulasi dinamis mencapai tekanan yang sama dengan keadaan tunak (Bagian [Katup](34-properti-dinamis-dynamic-properties-operasi-unit.md#sec:valve-dynamics)).



<a id="fig:dynwiz-result"></a>
![<span id="fig:dynwiz-result" data-label="fig:dynwiz-result"></span>Langkah Hasil (<em>Result</em>) pada Wisaya Dinamika (<em>Dynamics Wizard</em>).](images/screens111/dynwiz_result.png)

*Gambar 5: <span id="fig:dynwiz-result" data-label="fig:dynwiz-result"></span>Langkah Hasil (<em>Result</em>) pada Wisaya Dinamika (<em>Dynamics Wizard</em>).*



#### Set Peristiwa (*Event Sets*)

Kejadian Dinamis adalah perubahan properti yang terjadi pada langkah waktu tertentu. Sekelompok Kejadian Dinamis disebut Set Peristiwa.

Kejadian perubahan properti dapat bertransisi dari keadaan sebelumnya secara ’tiba-tiba’ (perubahan langkah), secara linear, log-linear, log-linear terbalik, atau acak di antara dua keadaan (keadaan acuan dan keadaan yang didefinisikan oleh kejadian itu sendiri).

#### Matriks Sebab-Akibat (*Cause-and-Effect Matrices*)

Matriks sebab-akibat memuat interlock pabrik. Setiap interlock dalam matriks memantau satu atau beberapa penyebab, dan ketika penyebab tersebut terpenuhi, interlock trip dan akibatnya mengambil alih pabrik sampai interlock pulih kembali atau, jika interlock tersebut terkunci, sampai interlock di-reset. Sebuah jadwal menjalankan matriks yang disebut oleh pengaturan Matriks sebab-akibat (*Cause-and-Effect Matrix*) miliknya, dan integrator mengevaluasi interlock setelah setiap langkah. Simulator Pelatihan Operator (*Operator Training Simulator*) menjalankan matriks yang sama sebagai interlock-nya, dan studi HAZOP, LOPA, dan Manajemen Perubahan (*Management of Change*) membacanya sebagai pengaman pabrik.

Sebuah interlock memiliki pengaturan berikut:

- **Penyebab** (*Causes*): penyebab **Alarm** terpenuhi selama alarm LL, L, H, atau HH dari sebuah indikator aktif. Penyebab **Bandingkan** (*Compare*) membandingkan sebuah properti dari suatu objek dengan sebuah nilai, dalam satuan penyebab tersebut (satuan kosong berarti SI), dan sebuah indikator dibandingkan berdasarkan pembacaannya. Penyebab **Interlock trip** (*Item tripped*) terpenuhi selama interlock lain dalam matriks yang sama berada dalam keadaan trip, sehingga terjadi trip berantai.

- **Logika** (*Logic*): interlock trip ketika semua penyebabnya terpenuhi, ketika salah satu penyebab terpenuhi, atau, dengan **Voting**, ketika paling sedikit sejumlah penyebab yang diminta interlock terpenuhi (2 untuk voting 2oo3).

- **Tunda** (*Delay*): penyebab harus terpenuhi selama sekian detik waktu simulasi sebelum interlock trip.

- **Terkunci** (*Latching*): jika interlock terkunci, interlock tetap dalam keadaan trip sampai di-reset; jika tidak, interlock pulih ketika penyebabnya hilang. Interlock baru bersifat terkunci. Interlock dalam berkas yang dibuat dengan versi lama tidak terkunci, karena matriks pertama pulih bersama alarmnya.

- **Tombol darurat** (*Emergency button*): tombol henti darurat di ruang kendali pada jendela DWSIM 3D membuat interlock trip.

- **Akibat** (*Effects*): **Tutup katup** (*Close valve*) dan **Buka katup** (*Open valve*) menggerakkan katup ke 0 % atau 100 % dan mengunci batangnya, agar pengendali dan operator tidak dapat menggerakkannya selama trip berlangsung. **Hentikan pompa** (*Stop pump*) menahan kecepatan target pompa pada nol, **Pengendali ke manual** (*Controller to manual*) mengalihkan pengendali PID ke mode manual dengan keluaran tertentu, dan **Atur properti** (*Set property*) menulis sebuah nilai ke sebuah properti pada setiap langkah.

Tab Matriks Sebab-Akibat (*Cause-and-Effect Matrices*) pada Manajer Dinamika (*Dynamics Manager*) menampilkan daftar matriks beserta interlock-nya. Pada antarmuka Klasik, **Edit interlock...** (*Edit item...*) membuka jendela tempat Anda mengedit penyebab dan akibat sebuah interlock, dan klik ganda pada penyebab atau akibatnya juga melakukan hal yang sama. Pada antarmuka Lintas Platform, editornya adalah kolom di sebelah kanan tab. Ketika sebuah run selesai, log menampilkan daftar interlock yang trip, beserta waktu trip dan penyebab pertamanya (penyebab yang melengkapi trip tersebut). Fluent API membangun interlock yang sama dengan DefineCauseAndEffectMatrix, dan metode ImportCauseAndEffect dan ExportCauseAndEffect miliknya membaca dan menulis workbook pada bagian berikutnya.

##### Workbook Excel untuk Matriks

**Ekspor ke Excel...** (*Export to Excel...*) menulis setiap matriks ke sebuah workbook, satu sheet per matriks, dengan tata letak matriks sebab-akibat sebuah pabrik: penyebab berada pada baris, akibat berada pada kolom, dan tanda X menandai akibat dari setiap interlock. **Impor dari Excel...** (*Import from Excel...*) membaca workbook dengan tata letak yang sama. Sebelum mengubah flowsheet, DWSIM menampilkan daftar matriks yang ditemukannya dan masalahnya, beserta sheet dan sel dari setiap masalah, dan jika workbook mengandung kesalahan, DWSIM tidak mengimpornya. Matriks yang namanya sama dengan salah satu matriks di flowsheet akan menggantikan interlock-nya. Interlock yang mempertahankan namanya juga mempertahankan identitasnya, sehingga studi LOPA tetap menemukan SIF-nya. Sebuah sheet memiliki tata letak berikut:

- **Nama matriks:** sel B1 memuat nama matriks. Jika B1 kosong, DWSIM menggunakan nama sheet.

- **Akibat** (*Effects*): setiap akibat adalah sebuah kolom, mulai dari kolom O. Baris 1 memuat jenis akibat (Close valve, Open valve, Stop pump, Controller to manual, atau Set property), baris 2 memuat tag objek, baris 3 memuat properti dari akibat Set property, baris 4 memuat nilai dari akibat Set property atau Controller to manual, dan baris 5 memuat satuannya.

- **Penyebab** (*Causes*): baris 6 memuat judul, dan mulai dari baris 7 setiap baris adalah sebuah penyebab. Kolom A sampai G memuat interlock dan pengaturannya: nama, status aktif (Yes atau No), logika (All, Any, atau voting seperti 2oo3), tunda dalam detik, terkunci, tombol darurat, dan catatan. Kolom H sampai N memuat penyebab: jenisnya (Alarm, Compare, atau Item tripped), tag objek (atau nama interlock, untuk Item tripped), properti, operator (\>, \>=, \<, \<=, =, atau \<\>), nilai, satuan, dan alarm (LL, L, H, atau HH).

- **Beberapa penyebab:** jika sel interlock pada sebuah baris kosong, baris tersebut menambahkan sebuah penyebab ke interlock di atasnya. Jika jenis sebuah penyebab kosong, DWSIM membacanya sebagai alarm ketika baris tersebut memiliki tingkat alarm, dan sebagai perbandingan ketika baris tersebut memiliki operator atau nilai.

- **Tanda:** tanda X pada kolom akibat di baris mana pun dari sebuah interlock menjadikan akibat tersebut bagian dari interlock, dan demikian pula tanda lain apa pun kecuali 0, No, dan -. Jika sebuah kolom setelah kolom akibat kosong pada baris 1 dan 2, DWSIM membiarkannya, sehingga kolom tersebut dapat memuat komentar.

DWSIM membaca kata kunci workbook (jenis penyebab dan akibat, All, Any, Yes, dan No) dalam bahasa Inggris, apa pun bahasa antarmukanya. Jika Anda membiarkan sel terkunci dari sebuah interlock kosong, interlock yang diimpor bersifat terkunci.

#### Integrator

Integrator adalah komponen yang bertanggung jawab menjalankan flowsheet secara berurutan dalam simulasi dinamis. Integrator dapat dikonfigurasi untuk berjalan selama durasi tertentu pada interval tetap, memicu solver neraca massa dan energi sesuai preferensi pengguna.

##### Variabel yang Dipantau (*Monitored Variables*)

Setiap Integrator dapat memiliki sekumpulan variabel yang dipantau, yaitu sekumpulan properti objek yang nilainya akan disimpan setelah setiap langkah integrasi. Nilai variabel yang dipantau dapat diekspor untuk divisualisasikan kemudian di Spreadsheet.

#### Jadwal (*Schedules*)

Jadwal adalah sekumpulan definisi yang, bersama-sama, dapat dianggap sebagai *studi kasus* dalam konteks simulasi dinamis. Sebuah Jadwal harus memiliki item berikut yang didefinisikan agar dapat berjalan:

- Integrator Terkait (*Associated Integrator*) (Wajib)

- Set Peristiwa (Opsional)

- Matriks Sebab-Akibat (Opsional)

- Keadaan Awal Diagram Alir (*Initial Flowsheet State*) (Opsional)

Sebuah Jadwal dapat dijalankan dari jendela **Kontrol Integrator** (*Integrator Controls*). Setelah menjalankan Jadwal, hasilnya (nilai variabel yang dipantau pada setiap langkah) dapat disalin ke spreadsheet baru.

