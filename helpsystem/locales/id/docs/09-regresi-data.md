# Regresi Data

Wisaya Regresi Data (*Data Regression*) mencocokkan parameter interaksi biner suatu paket properti dengan data kesetimbangan fasa terukur dari sepasang senyawa. Buka wisaya ini melalui **Berkas \> Studi Regresi Data Baru** (*File \> New Data Regression Study*) atau melalui kartu **Regresi Data** pada layar selamat datang di antarmuka Klasik, dan melalui **Alat \> Regresi Data** (*Tools \> Data Regression*) di antarmuka Lintas Platform. Wisaya ini juga terbuka ketika Anda membuka berkas kasus regresi (.dwrsd), dan dari parameter interaksi paket properti NRTL atau UNIQUAC: dengan tombol **Regresi** (*Regress*) di samping suatu pasangan di antarmuka Lintas Platform, dan dengan **Regress this binary** pada menu konteks suatu pasangan di antarmuka Klasik.

Wisaya ini mencocokkan parameter model-model berikut:

- NRTL (A12 dan A21 dalam cal/mol serta parameter non-keacakan alpha12), UNIQUAC dan Wilson (A12 dan A21 dalam cal/mol);

- Peng-Robinson, Soave-Redlich-Kwong dan Lee-Kesler-Plöcker (kij);

- Peng-Robinson-Stryjek-Vera 2 dalam bentuk Margules (PRSV2-M) dan van Laar (PRSV2-VL) (kij dan kji).

Wisaya ini menerima jenis data berikut:

- kesetimbangan uap-cair pada tekanan konstan (T-x-y), pada suhu konstan (P-x-y), atau dengan T dan P yang diukur di setiap titik (T-P-x-y);

- kesetimbangan cair-cair pada tekanan konstan (T-x-x), pada suhu konstan (P-x-x), atau dengan T dan P yang diukur di setiap titik (T-P-x-x);

- kesetimbangan padat-cair dari campuran yang memiliki titik eutektik dan dari larutan padat (suhu liquidus dan solidus).

Wisaya ini memiliki delapan langkah yang tercantum di sisi kirinya. Setelah Anda melihat suatu langkah, Anda dapat kembali ke langkah tersebut dengan mengklik namanya. Tidak ada yang berubah di luar wisaya sampai Anda mengklik **Selesai** (*Finish*) pada langkah terakhir, sehingga Anda dapat menjalankan regresi, melihat hasilnya, kembali ke data atau model, lalu menjalankannya lagi sebanyak yang Anda perlukan.

#### Titik Awal



<a id="fig:regression-start"></a>
![<span id="fig:regression-start" data-label="fig:regression-start"></span>Titik awal wisaya Regresi Data (<em>Data Regression</em>).](images/screens_regression/step1.png)

*Gambar 1: <span id="fig:regression-start" data-label="fig:regression-start"></span>Titik awal wisaya Regresi Data (<em>Data Regression</em>).*



Pilih **Regresi Baru** (*New Regression*) untuk memulai dari tabel kosong, **Buka Kasus Tersimpan** (*Open a Saved Case*) untuk melanjutkan regresi yang telah Anda simpan sebelumnya, atau **Buka Contoh** (*Open an Example*) untuk memuat salah satu contoh yang disertakan bersama DWSIM. Contoh-contoh tersebut mencakup data VLE, LLE dan SLE dengan model aktivitas dan persamaan keadaan.

Wisaya menyimpan kasus sebagai berkas teks dalam format JSON dengan ekstensi .dwrsd. Wisaya ini juga dapat membuka berkas biner .dwrsd dari DWSIM 2 sampai 10 dan berkas .dwrsd2 dari versi DWSIM 11 sebelumnya.

#### Komponen



<a id="fig:regression-compounds"></a>
![<span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Senyawa pada data dan jenis kesetimbangan.](images/screens_regression/step2.png)

*Gambar 2: <span id="fig:regression-compounds" data-label="fig:regression-compounds"></span>Senyawa pada data dan jenis kesetimbangan.*



Ketik judul regresi, lalu pilih senyawa pertama dan senyawa kedua pada kedua daftar. Cari dalam daftar berdasarkan nama, nomor CAS atau rumus. Fraksi mol pada data (x1 dan y1) adalah fraksi mol senyawa pertama, dan A12 adalah parameter senyawa pertama di dalam senyawa kedua.

Kemudian pilih jenis kesetimbangan (VLE, LLE, SLE atau larutan padat) dan besaran yang dijaga konstan oleh data: tekanan, suhu, atau tidak satu pun jika keduanya diukur di setiap titik.

#### Data Eksperimen



<a id="fig:regression-data"></a>
![<span id="fig:regression-data" data-label="fig:regression-data"></span>Data eksperimen untuk regresi.](images/screens_regression/step3.png)

*Gambar 3: <span id="fig:regression-data" data-label="fig:regression-data"></span>Data eksperimen untuk regresi.*



Jika data menjaga tekanan atau suhu tetap konstan, masukkan nilainya pada isian di bagian atas, dalam satuan apa pun. Tabel memiliki satu baris per titik dan satu kolom per nilai terukur. Pilih satuan suhu dan tekanan tabel pada daftar di atasnya. Jika Anda menghapus centang suatu titik pada kolom **Gunakan** (*Use*), regresi tidak menyertakan titik tersebut, dan titik itu tetap berada di tabel.

Ada lima cara untuk mengisi tabel:

- **Mengetik titik-titik:** klik **Tambah Baris** (*Add Row*) lalu ketik nilai setiap titik.

- **Menempel dari spreadsheet:** salin satu blok sel di spreadsheet, klik sel pertama tabel, lalu tekan Ctrl+V. Blok tersebut mengisi tabel mulai dari sel itu, dan tabel mendapat baris baru jika blok melewati baris terakhir. **Tempel dari Papan Klip** (*Paste From the Clipboard*) melakukan hal yang sama untuk seluruh tabel.

- **Mengimpor berkas:** pilih buku kerja XLSX (wisaya membaca lembar pertamanya) atau berkas CSV, TSV, atau TXT di **Impor titik-titik dari berkas** (*Import the points from a file*). Jika baris pertama memuat judul seperti T, P, x1, y1 (x1 dan x2 untuk LLE; x1, Liquidus T, dan Solidus T untuk SLE; T, g1, dan g2 untuk koefisien aktivitas pada pengenceran tak hingga), wisaya menempatkan setiap kolom menurut judulnya, dan wisaya membaca satuan dari judul seperti `T (K)` atau `P / kPa`. Jika berkas tidak memiliki judul, kolom-kolomnya mengikuti urutan tabel. Jika **Impor akan menggantikan titik-titik pada tabel** (*An import replaces the points of the table*) dicentang, hasil impor menggantikan titik-titik yang sebelumnya ada di tabel.

- **Cari di KDB (*Search the KDB*):** mengunduh data VLE pasangan tersebut dari Korean Thermophysical Properties Data Bank.

- **Cari di Basis Data Lokal (*Search the Local Database*):** mencari dalam basis data kesetimbangan fasa lokal yang dijelaskan pada Bagian [Mencari Data Kesetimbangan Fasa Biner](#sub:regression-thermoml).

Jika suatu titik VLE memiliki komposisi dan suhu atau tekanan, **Hitung Nilai yang Kosong** (*Calculate the Missing Values*) menghitung nilai titik yang masih kosong (T, P, x1 atau y1) dengan suatu model dan parameter dari bank datanya: titik gelembung dari komposisi cair, atau titik embun dari komposisi uap.

Di bawah tabel, wisaya memeriksa data saat Anda mengetik: wisaya menandai fraksi mol di luar rentang 0 sampai 1, nilai kosong yang diperlukan data, titik yang mengulang titik sebelumnya, dan tabel yang jumlah titiknya lebih sedikit daripada jumlah parameter model. Grafik menampilkan titik-titik tersebut.

Untuk data T-x-y dan P-x-y, wisaya juga menjalankan uji luas Herington. Uji ini menghitung koefisien aktivitas dari data dengan uap ideal dan tekanan uap senyawa, lalu membandingkan luas $\ln(\gamma_{1}/\gamma_{2})$ di atas dan di bawah nol sebagai fungsi $x_{1}$ . D adalah luas bersih dibagi luas total, dalam persen. Data isobarik lolos uji jika $D-J<10$ , dengan $J=150\,(T_{max}-T_{min})/T_{min}$ , dan data isotermal lolos jika $D<10$ . Data jarang mencakup x1 dari 0 sampai 1, jadi gunakan uji ini sebagai panduan. Jika data tidak lolos uji, periksa komposisi uap, atau cocokkan hanya suhu atau tekanannya.

Regresi dapat mencocokkan lebih dari satu tabel sekaligus. **Tambah Set Data** (*Add a Data Set*) menambahkan tabel jenis lain: VLE T-x-y, P-x-y, atau T-P-x-y, LLE, koefisien aktivitas pada pengenceran tak hingga, atau azeotrop. Setiap set memiliki tabelnya sendiri, suhu atau tekanan konstannya sendiri, dan bobotnya sendiri, dan **Set data di tabel** (*Data set in the table*) memilih set yang ditampilkan tabel. **Hapus Set Data Ini** (*Remove This Data Set*) menghapus set yang ada di tabel. Data utama, yang jenisnya dipilih pada langkah Komponen (*Compounds*), selalu dipertahankan.

- **Koefisien aktivitas pada pengenceran tak hingga** (*Activity coefficients at infinite dilution*): setiap titik memiliki suhu dan koefisien aktivitas pada pengenceran tak hingga dari senyawa pertama di dalam senyawa kedua (g1), dari senyawa kedua di dalam senyawa pertama (g2), atau keduanya. Model menghitungnya pada fraksi mol 1E-8, dan data ini memerlukan model aktivitas (NRTL, UNIQUAC, atau Wilson).

- **Azeotrop** (*Azeotropes*): setiap titik memiliki suhu, tekanan, dan fraksi mol senyawa pertama dalam azeotrop. Model menghitung titik gelembung cairan tersebut pada tekanan itu, dan regresi membandingkan suhu gelembung dengan suhu terukur serta komposisi uap dengan komposisi cairan, karena keduanya sama pada azeotrop.

Jika ada lebih dari satu set data, fungsi objektif menjumlahkan rata-rata kuadrat deviasi setiap set dikali bobotnya. Agar set dengan jenis yang berbeda dapat dijumlahkan, deviasi suhu dan tekanan dibagi dengan nilai terukur, deviasi fraksi mol dipakai apa adanya, dan deviasi koefisien aktivitas dihitung pada skala logaritmik, semuanya dalam persen. Bobot 0 mengeluarkan suatu set dari pencocokan, dan hasilnya tetap menunjukkan bagaimana model memprediksi set tersebut.

#### Model



<a id="fig:regression-model"></a>
![<span id="fig:regression-model" data-label="fig:regression-model"></span>Model dan parameternya.](images/screens_regression/step4.png)

*Gambar 4: <span id="fig:regression-model" data-label="fig:regression-model"></span>Model dan parameternya.*



Wisaya merekomendasikan hingga tiga model untuk senyawa dan data tersebut: model aktivitas (NRTL, UNIQUAC, Wilson) untuk VLE senyawa polar pada tekanan rendah, untuk LLE dan untuk SLE, serta persamaan keadaan untuk hidrokarbon, gas dan tekanan di atas 10 bar. Lee-Kesler-Plöcker ditempatkan paling atas jika gas ringan seperti hidrogen bertemu dengan senyawa yang lebih berat. Anda dapat memilih model lain mana pun dalam daftar. Model Wilson tidak dapat menggambarkan dua fasa cair, sehingga wisaya tidak menawarkannya untuk data LLE.

Tabel parameter memuat nilai awal dan batas setiap parameter. Centang **Tetap** (*Fixed*) untuk menjaga suatu parameter pada nilai awalnya, misalnya alpha12 NRTL pada 0.3. Nilai awal yang baik itu penting, karena dua set parameter yang berbeda dapat menggambarkan beberapa titik sama baiknya. Tombol-tombol di bawah tabel membantu hal ini:

- **Perkirakan dengan UNIFAC** (*Estimate With UNIFAC*) dan **Perkirakan dengan Modified UNIFAC (Dortmund) (*Estimate With Modified UNIFAC (Dortmund)*):** mencocokkan parameter model aktivitas dengan koefisien aktivitas yang diprediksi UNIFAC dari struktur senyawa.

- **Gunakan Nilai Bank Data (*Use the Databank Values*):** mengambil parameter yang dimiliki bank data DWSIM untuk pasangan tersebut, jika tersedia.

- **Atur Ulang Parameter (*Reset the Parameters*):** mengembalikan parameter ke nilai dan batas bawaan model.

Jika **Uap ideal** (*Ideal vapor*) dicentang, koefisien fugasitas uap bernilai 1 dan seluruh ketidakidealan berada pada cairan; jika tidak dicentang, Peng-Robinson menghitung uapnya. Gunakan parameter tersebut dalam simulasi dengan pilihan yang sama. Untuk UNIQUAC dan NRTL dengan data pada lebih dari satu suhu, **Ketergantungan A12 dan A21 terhadap suhu** (*Temperature dependence of A12 and A21*) mencocokkan A12 dan A21 sebagai $A+B\,T$ atau $A+B\,T+C\,T^{2}$ , dengan T dalam K, terhadap semua titik dari semua set data sekaligus, dan alpha12 tetap konstan. Jika data berupa satu tabel saja, wisaya terlebih dahulu mencocokkan parameter pada setiap suhu dan menarik garis lurus atau parabola melalui parameter tersebut, lalu pencocokan semua titik dimulai dari sana. Jika ada beberapa set data, $A+B\,T+C\,T^{2}$ dimulai dari $A+B\,T$ . Hasilnya memuat A, B, dan C untuk kedua parameter. Jika parameter yang dicocokkan dengan koefisien aktivitas pada pengenceran tak hingga memprediksi dua cairan padahal data tidak menunjukkannya, alpha12 yang dibiarkan bebas mungkin membantu.

#### Opsi Regresi



<a id="fig:regression-options"></a>
![<span id="fig:regression-options" data-label="fig:regression-options"></span>Opsi regresi.](images/screens_regression/step5.png)

*Gambar 5: <span id="fig:regression-options" data-label="fig:regression-options"></span>Opsi regresi.*



Regresi meminimalkan jumlah kuadrat deviasi antara nilai yang dihitung model dan nilai terukur. Untuk data VLE, regresi dapat meminimalkan deviasi suhu atau tekanan gelembung dan fraksi mol uap (direkomendasikan), deviasi suhu atau tekanan saja, atau deviasi komposisi uap saja. Untuk data LLE, regresi meminimalkan deviasi komposisi kedua cairan, dan untuk data SLE, deviasi suhu liquidus dan solidus. Jika **Deviasi relatif** (*Relative deviations*) dicentang, setiap deviasi dibagi dengan nilai terukur, sehingga nilai yang kecil berbobot sama dengan nilai yang besar. Jika ada lebih dari satu set data, wisaya tidak menampilkan **Deviasi relatif**, karena dalam hal itu deviasi suhu dan tekanan selalu relatif.

Nilai bawaan sesuai untuk sebagian besar data: IPOPT sebagai pengoptimasi, toleransi 1E-5 dan 250 iterasi. Jika IPOPT tidak bergerak dari nilai awal, wisaya melanjutkan dengan Limited Memory BFGS dari nilai tersebut dan menyebutkannya di hasil. Daftar pengoptimasi juga memuat Truncated Newton, Nelder-Mead Simplex Downhill dan metode stokastik dari pustaka SwarmOps.

#### Jalankan



<a id="fig:regression-run"></a>
![<span id="fig:regression-run" data-label="fig:regression-run"></span>Proses regresi, dengan fungsi objektif pada setiap evaluasi.](images/screens_regression/step6.png)

*Gambar 6: <span id="fig:regression-run" data-label="fig:regression-run"></span>Proses regresi, dengan fungsi objektif pada setiap evaluasi.*



Klik **Jalankan Regresi** (*Run the Regression*). Selama regresi berjalan, grafik menampilkan fungsi objektif pada setiap evaluasi dan nilai terbaik sejauh ini, dan log mencantumkan parameter setiap evaluasi. Anda dapat mengklik **Batal** (*Cancel*) kapan saja; wisaya menyimpan parameter terbaik yang ditemukan sampai saat itu. **Hitung dengan Nilai Awal** (*Calculate With the Initial Values*) menghitung titik-titik sekali dengan nilai awal, tanpa pengoptimasi, sehingga Anda dapat melihat seberapa jauh model berawal dari data.

Jika Anda mengubah data, model atau opsi setelah regresi dijalankan, wisaya meminta Anda menjalankan regresi lagi sebelum melanjutkan.

#### Hasil



<a id="fig:regression-results"></a>
![<span id="fig:regression-results" data-label="fig:regression-results"></span>Hasil: parameter, deviasi dan diagram fasa.](images/screens_regression/step7.png)

*Gambar 7: <span id="fig:regression-results" data-label="fig:regression-results"></span>Hasil: parameter, deviasi dan diagram fasa.*



Ringkasan mencantumkan parameter, dan untuk setiap besaran terukur, deviasi absolut rata-rata (AAD), deviasi relatif absolut rata-rata (AARD, dalam persen, dengan suhu dalam K) dan deviasi terbesar beserta titiknya. Ringkasan juga memberi peringatan jika suatu parameter berakhir pada salah satu batasnya, jika pengoptimasi menggunakan seluruh iterasinya, jika model tidak dapat menghitung beberapa titik, dan jika suatu deviasi besar.

Jika ada lebih dari satu set data, ringkasan mencantumkan deviasi setiap set, dan **Set data** (*Data set*) memilih set yang ditampilkan grafik dan tabel. Untuk koefisien aktivitas pada pengenceran tak hingga, grafik menampilkannya terhadap suhu. Untuk azeotrop, grafik menampilkan suhu terukur dan suhu gelembung yang dihitung model pada komposisi dan tekanan setiap azeotrop.

Grafik menampilkan diagram fasa dengan titik terukur dan kurva model, nilai yang dihitung model terhadap nilai terukur, atau deviasi relatif setiap titik. Untuk data T-x-y, P-x-y dan SLE, kurva diagram fasa mencakup seluruh rentang komposisi. Tabel di bawah grafik mencantumkan nilai terukur dan nilai terhitung setiap titik.

Untuk memperbaiki kecocokan, kembali ke data, model atau opsi melalui langkah-langkah di sebelah kiri, lalu jalankan lagi. **Gunakan Nilai Ini sebagai Nilai Awal** (*Use These Values as the Initial Values*) memulai proses berikutnya dari parameter yang ditemukan.

#### Gunakan Hasil



<a id="fig:regression-use"></a>
![<span id="fig:regression-use" data-label="fig:regression-use"></span>Apa yang dilakukan Selesai (<em>Finish</em>) terhadap parameter.](images/screens_regression/step8.png)

*Gambar 8: <span id="fig:regression-use" data-label="fig:regression-use"></span>Apa yang dilakukan Selesai (<em>Finish</em>) terhadap parameter.*



Centang apa yang dilakukan **Selesai** (*Finish*) terhadap parameter:

- **Tulis parameter ke paket properti di diagram alir (*Write the parameters into a property package of the flowsheet*):** opsi ini muncul jika suatu simulasi sedang terbuka dan memiliki paket properti dengan model tersebut. Wisaya hanya menulis parameter pasangan tersebut, dan pasangan lainnya tetap mempertahankan nilainya. Hitung ulang diagram alir agar parameter tersebut digunakan.

- **Simpan kasus regresi (*Save the regression case*):** menyimpan senyawa, data, model, opsi dan log ke dalam berkas .dwrsd.

- **Tambahkan parameter ke basis data parameter interaksi (XML) (*Add the parameters to an interaction parameter database (XML)*):** paket properti dapat memuat parameter dari berkas ini di editornya. Jika berkas sudah memiliki parameter untuk pasangan dan model yang sama, parameter baru menggantikannya.

- **Ekspor tabel titik (CSV) (*Export the table of points (CSV)*):** menyimpan nilai terukur dan nilai terhitung setiap titik.

Jika editor paket properti membuka wisaya untuk suatu pasangan, wisaya dimulai dengan senyawa dari pasangan tersebut dan model tersebut, dan Selesai mengirimkan parameter kembali ke editor.

#### Mencari Data Kesetimbangan Fasa Biner {#sub:regression-thermoml}

Tombol **Cari di Basis Data Lokal** (*Search the Local Database*) pada langkah Data Eksperimen (*Experimental Data*) mencari set data kesetimbangan fasa biner dalam salinan luring arsip NIST ThermoML. Pencarian pertama meminta Anda mengunduh basis data (sekitar 94 MB, 800 MB setelah terpasang), yang disimpan di `%LOCALAPPDATA%/DWSIM/PhaseEquilibrium`; setelah itu, pencarian berjalan secara luring.

Pencarian menemukan set data untuk pasangan tersebut, disaring menurut jenis kesetimbangan di wisaya, lalu mencantumkannya berdasarkan jumlah titik, dengan jenis kesetimbangan, rentang T dan P, metode pengukuran dan sitasi (penulis, jurnal, tahun dan DOI). Ketika Anda memilih suatu set data, titik-titiknya masuk ke tabel: suhu, tekanan dan fraksi mol cair, serta fraksi mol uap untuk data VLE.

