# Pembuat Senyawa

Pembuat Senyawa (*Compound Creator*) membuat senyawa yang tidak dimiliki bank data: molekul dari strukturnya atau dari properti yang Anda ketahui, senyawa yang diimpor dari suatu sumber, salinan senyawa bank data yang Anda ubah, padatan, biomassa, atau black oil. Pembuat Senyawa adalah wisaya yang sama di antarmuka Klasik dan Lintas Platform, dan wisaya ini menggantikan Pembuat Senyawa, jendela Buat Padatan Baru (*Create New Solid*), pembuat senyawa Biomassa dan Black Oil, serta jendela impor senyawa dari versi sebelumnya.

Buka wisaya ini dengan salah satu cara berikut:

- melalui kartu **Senyawa dan Data** (*Compounds and Data*) di layar sambutan;

- melalui **Berkas \> Studi Pembuat Senyawa Baru** (*File \> New Compound Creator Study*), **Berkas \> Wisaya Pembuat Senyawa** (*File \> Compound Creator Wizard*) atau **Alat \> Wisaya Pembuat Senyawa** (*Tools \> Compound Creator Wizard*) dari sebuah simulasi di antarmuka Klasik, dan melalui **Alat \> Buat Senyawa** (*Tools \> Create Compound*) dari sebuah simulasi di antarmuka Lintas Platform;

- melalui tombol impor senyawa di pengaturan simulasi (Thermo dan Chemicals, sumber daring, basis data ThermoData lokal), yang membuka wisaya langsung pada sumber tersebut, dan melalui item **Tambah dari sumber lain** (*Add From Other Sources*) pada langkah Senyawa di wisaya Simulasi Baru (*New Simulation*);

- dengan membuka berkas studi (.dwcsd2, atau berkas biner .dwcsd dari versi sebelumnya), atau berkas senyawa (.json) melalui **Berkas \> Buka** (*File \> Open*).

Langkah-langkah wisaya tercantum di sisi kiri, dan langkah-langkah tersebut bergantung pada jenis senyawa. Setelah Anda melihat suatu langkah, Anda dapat kembali ke langkah tersebut dengan mengklik namanya. Tidak ada yang berubah di luar wisaya sampai Anda mengklik **Selesai** (*Finish*) pada langkah terakhir. Jika wisaya dibuka di atas sebuah simulasi, Selesai dapat menambahkan senyawa ke simulasi tersebut.

#### Titik Awal



<a id="fig:compound-start"></a>
![<span id="fig:compound-start" data-label="fig:compound-start"></span>Titik awal Pembuat Senyawa (<em>Compound Creator</em>).](images/screens_compound/step1.png)

*Gambar 1: <span id="fig:compound-start" data-label="fig:compound-start"></span>Titik awal Pembuat Senyawa (<em>Compound Creator</em>).*



Pilih apa yang Anda ketahui tentang senyawa tersebut:

- **Dari Struktur (*From the Structure*):** ketik SMILES molekul atau hitung gugus-gugusnya. Pembuat senyawa memperkirakan konstanta dan properti dari gugus-gugus tersebut.

- **Dari Properti yang Diketahui (*From Known Properties*):** ketik berat molekul, titik didih, titik kritis, dan data lain yang Anda ketahui, lalu pembuat senyawa memperkirakan sisanya.

- **Impor dari Sumber (*Import from a Source*):** cari di basis data senyawa murni lokal, Cheméo, atau pustaka Thermo dan Chemicals, atau baca senyawa dari berkas JSON.

- **Salin Senyawa dari Bank Data (*Copy a Databank Compound*):** mulai dari senyawa bank data dan ubah yang Anda perlukan, misalnya namanya atau salah satu persamaannya.

- **Padatan** (*A Solid*), **Biomassa** (*A Biomass*) dan **Black Oil:** jenis senyawa yang memiliki langkah tersendiri, yang dijelaskan di bawah.

- **Buka Studi yang Tersimpan (*Open a Saved Study*):** lanjutkan senyawa yang Anda simpan sebagai studi.

#### Sumber



<a id="fig:compound-source"></a>
![<span id="fig:compound-source" data-label="fig:compound-source"></span>Pencarian pada suatu sumber.](images/screens_compound/source.png)

*Gambar 2: <span id="fig:compound-source" data-label="fig:compound-source"></span>Pencarian pada suatu sumber.*



Langkah ini muncul ketika Anda mengimpor atau menyalin senyawa. Untuk mengimpor, pilih sumbernya, ketik nama, nomor CAS, atau rumus, lalu klik **Cari** (*Search*). Kemudian pilih senyawa di hasil pencarian dan klik **Impor Senyawa yang Dipilih** (*Import the Selected Compound*). Untuk membaca berkas JSON, pilih **Berkas JSON** (*JSON file*) sebagai sumber dan pilih berkasnya. Untuk menyalin senyawa bank data, pilih senyawa tersebut di daftar, yang dapat Anda cari berdasarkan nama, nomor CAS, atau rumus.

Basis data senyawa murni lokal (ThermoData) adalah cache luring dari data eksperimen senyawa murni NIST ThermoML Archive. Saat pertama kali menggunakannya, unduh basis data tersebut dengan **Unduh Basis Data** (*Download the Database*). Untuk senyawa yang Anda pilih, pembuat senyawa mengambil rekaman terbaik dari setiap properti (hasil pencocokan yang diberikan sumber, lalu rekaman dengan titik lebih banyak, lalu publikasi terbaru), mencocokkan persamaan tekanan uap DIPPR-101 dengan titik-titik data jika jumlahnya cukup, dan mengambil SMILES dari PubChem jika rekaman tidak memilikinya.

Nilai yang diberikan suatu sumber disimpan apa adanya, dan pembuat senyawa memperkirakan nilai lainnya pada langkah berikutnya. Jika suatu sumber menyimpan koefisien persamaannya dalam satuannya sendiri (ChemSep atau KDB, yang densitas cairnya dalam kmol/m3), koefisien tersebut dikonversi ke satuan senyawa User, dan pembuat senyawa memberi peringatan jika tidak dapat mengetahui satuan suatu sumber.

#### Identifikasi

Ketik nama senyawa dan, jika ada, nomor CAS, rumus, dan komentarnya. Simulasi dan paket properti mengenali senyawa berdasarkan namanya, sehingga nama tersebut harus berbeda dari nama senyawa bank data. Jika senyawa memiliki gugus, pembuat senyawa menuliskan rumusnya dari gugus tersebut.

#### Struktur



<a id="fig:compound-structure"></a>
![<span id="fig:compound-structure" data-label="fig:compound-structure"></span>Gugus-gugus struktur molekul.](images/screens_compound/step3.png)

*Gambar 3: <span id="fig:compound-structure" data-label="fig:compound-structure"></span>Gugus-gugus struktur molekul.*



Gugus-gugus molekul menjadi dasar perkiraan konstanta dan parameter model UNIFAC. Ketik SMILES molekul dan klik **Temukan Gugus dalam SMILES** (*Find the Groups in the SMILES*): pembuat senyawa memecah molekul menjadi gugus UNIFAC, gugus kedua model Modified UNIFAC (Dortmund dan NIST), dan gugus Joback, lalu melaporkan gugus mana yang mencakup seluruh molekul. **Ambil Gugus dari DDB** (*Get the Groups from the DDB*) membaca gugus UNIFAC dan Modified UNIFAC senyawa dari Dortmund Data Bank berdasarkan nomor CAS-nya, melalui internet.

Tabel gugus menunjukkan jumlah setiap gugus, dan Anda dapat mengubahnya atau mengetik gugus suatu molekul tanpa SMILES. Pilih tabel di daftar **Gugus** (*Groups*), dan centang **Tampilkan hanya gugus molekul** (*Show only the groups of the molecule*) untuk menyembunyikan gugus lainnya. Tabel Joback menunjukkan gugus yang berasal dari struktur, dan Anda dapat menambahkan gugus ke dalamnya. Tabel terakhir menambahkan atom yang tidak dimiliki gugus-gugus tersebut.

Jika molekul memiliki SMILES, gugus Joback berasal dari SMILES tersebut, karena SMILES membedakan karbon cincin; jika tidak, gugus Joback berasal dari gugus UNIFAC, seperti pada versi sebelumnya. Metode Joback mencakup karbon, hidrogen, oksigen, nitrogen, belerang, dan halogen. Jika ada atom lain, pembuat senyawa tidak memperkirakan konstanta dari gugus, kecuali Anda mencentang **Perkirakan konstanta meskipun metode Joback tidak mencakup setiap atom** (*Estimate the constants even when the Joback method doesn’t cover every atom*).

#### Konstanta



<a id="fig:compound-constants"></a>
![<span id="fig:compound-constants" data-label="fig:compound-constants"></span>Konstanta senyawa.](images/screens_compound/step4.png)

*Gambar 4: <span id="fig:compound-constants" data-label="fig:compound-constants"></span>Konstanta senyawa.*



Tabel mencantumkan konstanta senyawa, dalam satuan suhu dan tekanan yang Anda pilih di atasnya. Jika kotak **Perkirakan** (*Estimate*) dicentang, pembuat senyawa memperkirakan nilainya. Ketika Anda mengetik suatu nilai, centang pada kotak tersebut dihapus, nilainya disimpan, dan perkiraan yang bergantung padanya menggunakan nilai tersebut. Kolom **Asal** (*Origin*) menunjukkan apakah suatu nilai diperkirakan, diketik, atau diimpor (beserta nama sumbernya).

Perkiraan yang digunakan adalah metode Joback untuk titik didih, suhu, tekanan, dan kompresibilitas kritis, titik leleh, entalpi peleburan, serta entalpi dan energi Gibbs pembentukan. Faktor asentrik dihitung dari titik didih dan titik kritis dengan korelasi Lee-Kesler, dan parameter Chao-Seader dihitung dari nilai-nilai yang sama. Parameter volume dan luas UNIQUAC adalah jumlah parameter gugus UNIFAC. **Perkirakan Ulang Semua Nilai** (*Estimate Every Value Again*) mencentang setiap kotak dan memperkirakan setiap nilai dari gugus.

#### Properti yang Bergantung pada Suhu



<a id="fig:compound-tdep"></a>
![<span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Persamaan tekanan uap yang dicocokkan dengan titik-titik terukur.](images/screens_compound/step5.png)

*Gambar 5: <span id="fig:compound-tdep" data-label="fig:compound-tdep"></span>Persamaan tekanan uap yang dicocokkan dengan titik-titik terukur.*



Pilih properti di daftar: tekanan uap, kapasitas panas gas ideal dan cair, densitas, viskositas, dan konduktivitas termal cairan, serta densitas dan kapasitas panas padatan. Untuk setiap properti, pilih sumber nilainya:

- **Perkirakan (*Estimate*):** mesin perhitungan memperkirakan properti (Lee-Kesler untuk tekanan uap, Rackett untuk densitas cair, Rowlinson-Bondi untuk kapasitas panas cair), dan pembuat senyawa memperkirakan kapasitas panas gas ideal dari gugus Joback serta densitas padatan dari densitas cair pada titik leleh.

- **Ketik koefisien (*Type the coefficients*):** pilih salah satu persamaan DWSIM, atau tulis ekspresi dalam T, lalu ketik koefisien A sampai E. Persamaan mengembalikan properti dalam satuan senyawa User (Pa, J/(kmol.K), kg/m3 untuk densitas cair, kmol/m3 untuk densitas padatan, Pa.s, W/(m.K)).

- **Cocokkan dengan titik (*Fit to points*):** ketik atau tempel titik-titik terukur, atau impor titik-titik tersebut dari spreadsheet atau berkas teks, lalu klik **Cocokkan Persamaan** (*Fit the Equation*). Pembuat senyawa mencocokkan persamaan DWSIM yang sesuai untuk properti tersebut (101 untuk tekanan uap dan viskositas cair, 105 untuk densitas cair, dan polinomial untuk properti lainnya) dan menampilkan deviasi rata-rata terhadap titik-titik tersebut.

Grafik menampilkan kurva properti dan, untuk pencocokan, titik-titik terukur.

#### Padatan, Biomassa, dan Black Oil



<a id="fig:compound-blackoil"></a>
![<span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Data suatu black oil.](images/screens_compound/blackoil.png)

*Gambar 6: <span id="fig:compound-blackoil" data-label="fig:compound-blackoil"></span>Data suatu black oil.*



Ketiga jenis senyawa ini memiliki langkah tersendiri sebagai pengganti langkah struktur, konstanta, dan properti yang bergantung pada suhu:

- **Padatan:** berat molekul, densitas, kapasitas panas, serta entalpi dan energi Gibbs pembentukan. Senyawa ini memiliki titik leleh, titik didih, dan titik kritis yang jauh di atas suhu proses mana pun, sehingga senyawa ini tidak meleleh atau menguap dalam suatu proses.

- **Biomassa:** rumus unsur (C, H, O, N, dan S), jenis biomassa, C-mol per mol, dan nilai bawaan kinetika yang menjadi titik awal bioreaktor. Langkah ini menampilkan berat molekul, derajat reduksi, dan entalpi pembentukan yang diperoleh dari rumus tersebut.

- **Black Oil:** gravitasi API minyak, berat jenis gas, rasio gas-minyak, water cut, dua titik opsional viskositas minyak, dan titik PVT laboratorium yang mengkalibrasi korelasi paket properti Black Oil. **Kalibrasi dengan Data Laboratorium** (*Calibrate With the Lab Data*) mencocokkan pengali Rs, Bo, titik gelembung, dan viskositas minyak.

#### Tinjauan



<a id="fig:compound-review"></a>
![<span id="fig:compound-review" data-label="fig:compound-review"></span>Tinjauan senyawa.](images/screens_compound/step6.png)

*Gambar 7: <span id="fig:compound-review" data-label="fig:compound-review"></span>Tinjauan senyawa.*



Tinjauan menampilkan nilai-nilai utama senyawa dan asal setiap properti yang bergantung pada suhu, serta mencantumkan pemeriksaan senyawa: berat molekul yang tidak sesuai dengan rumus, titik kritis yang tampak disalin dari senyawa lain, kapasitas panas yang tidak ada, pencocokan yang tidak berhasil, dan sebagainya. Pemeriksaan ini tidak menghentikan Anda untuk melanjutkan. Untuk membandingkan senyawa dengan senyawa bank data, pilih salah satu senyawa di daftar: grafik menampilkan kurva keduanya untuk properti yang ditampilkan pada langkah sebelumnya.

#### Gunakan Senyawa



<a id="fig:compound-use"></a>
![<span id="fig:compound-use" data-label="fig:compound-use"></span>Apa yang dilakukan Selesai (<em>Finish</em>) terhadap senyawa.](images/screens_compound/step7.png)

*Gambar 8: <span id="fig:compound-use" data-label="fig:compound-use"></span>Apa yang dilakukan Selesai (<em>Finish</em>) terhadap senyawa.*



Pilih apa yang dilakukan Selesai terhadap senyawa:

- **Tambahkan senyawa ke simulasi (*Add the compound to the simulation*):** senyawa masuk ke daftar senyawa simulasi tempat wisaya dibuka, dan ke setiap aliran material. Jika simulasi sudah memiliki senyawa dengan nama tersebut, nilainya diganti, dan aliran tetap menyimpannya.

- **Simpan senyawa sebagai berkas JSON (*Save the compound as a JSON file*):** simulasi mana pun dapat memuat berkas tersebut di pengaturan senyawa.

- **Tambahkan senyawa ke basis data pengguna (XML) (*Add the compound to a user database (XML)*):** jika berkas tersebut sudah memiliki senyawa dengan nama yang sama, senyawa itu akan diganti.

- **Simpan senyawa untuk sesi berikutnya (*Keep the compound for the next sessions*):** DWSIM memuat senyawa ini bersama bank data dari folder addcomps setiap kali DWSIM dijalankan.

- **Simpan studi (*Save the study*):** studi menyimpan gugus, titik-titik, dan pilihan pembuat senyawa, sehingga Anda dapat membukanya lagi dan mengubah senyawa.

Biomassa dan black oil secara bawaan disimpan untuk sesi berikutnya. Pada versi sebelumnya, DWSIM harus dimulai ulang sebelum dapat menggunakannya; sekarang Selesai juga menambahkannya ke simulasi yang terbuka.

