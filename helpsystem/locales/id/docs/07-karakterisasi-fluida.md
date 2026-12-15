# Karakterisasi Fluida

Wisaya Karakterisasi Fluida (*Fluid Characterization*) membuat pseudokomponen suatu fluida dari analisisnya: properti curah fraksi plus (C7+), kurva distilasi, tabel potongan, atau assay tersimpan. Wisaya ini juga membagi polimer menjadi potongan-potongan menurut distribusi massa molarnya, membangun kopolimer untuk PC-SAFT dan, dengan paket Asfaltena (PC-SAFT), mengarakterisasi minyak dari analisis SARA-nya. Wisaya ini sama di antarmuka Klasik dan di antarmuka Lintas Platform, dan menggantikan jendela karakterisasi C7+, karakterisasi kurva distilasi, tabel pseudokomponen curah, pengelola assay minyak bumi, karakterisasi polimer, dan karakterisasi asfaltena dari versi sebelumnya.

Buka wisaya ini dengan salah satu cara berikut:

- melalui **Alat \> Karakterisasi Fluida** (*Tools \> Fluid Characterization*) pada simulasi, di kedua antarmuka;

- melalui tombol-tombol grup Fraksi Minyak Bumi (*Petroleum Fractions*) di pengaturan senyawa simulasi, yang membuka wisaya pada properti curah, pada assay tersimpan, atau pada kurva distilasi;

- melalui **Fraksi minyak bumi (C7+)** (*Petroleum Fractions (C7+)*) dan **Fraksi minyak bumi dari kurva distilasi** (*Petroleum Fractions From Distillation Curves*) pada langkah Komponen (*Compounds*) di wisaya Simulasi Baru (*New Simulation*).

Langkah-langkahnya tercantum di sisi kiri wisaya, dan langkah-langkah tersebut bergantung pada titik awal. Setelah Anda melihat suatu langkah, Anda dapat kembali ke langkah itu dengan mengeklik namanya, mengubah data, dan melihat pseudokomponen lagi. Simulasi tidak berubah sama sekali sampai Anda mengeklik **Selesai** (*Finish*) pada langkah terakhir.

#### Titik Awal



<a id="fig:fluid-start"></a>
![<span id="fig:fluid-start" data-label="fig:fluid-start"></span>Titik awal wisaya Karakterisasi Fluida (<em>Fluid Characterization</em>).](images/screens_fluid/start.png)

*Gambar 1: <span id="fig:fluid-start" data-label="fig:fluid-start"></span>Titik awal wisaya Karakterisasi Fluida (<em>Fluid Characterization</em>).*



Pilih apa yang Anda ketahui tentang fluida tersebut:

- **Properti Curah Fraksi Plus (*Bulk Properties of a Plus Fraction*):** berat molekul, berat jenis, atau titik didih rata-rata fraksi C7+. Wisaya membaginya menjadi pseudokomponen dengan distribusi gamma dari properti-properti ini (Whitson).

- **Kurva Distilasi (*Distillation Curve*):** kurva TBP (ASTM D2892), ASTM D86, D1160, D2887, atau EFV, yang dikonversi oleh wisaya menjadi kurva TBP lalu dipotong menjadi pseudokomponen.

- **Tabel Pseudokomponen (*Table of Pseudocomponents*):** satu baris per pseudokomponen dengan apa yang Anda ketahui tentangnya. Korelasi memperkirakan nilai yang dibiarkan kosong pada baris tersebut.

- **Assay Tersimpan (*Saved Assay*):** assay yang disimpan oleh suatu karakterisasi di dalam simulasi, atau berkas assay (.dwasf). Langkah-langkah berikutnya menampilkan datanya, dan Anda dapat mengubahnya sebelum karakterisasi.

- **Polimer (*Polymer*):** potongan-potongan polimer menurut distribusi massa molarnya, atau kopolimer dari dua unit ulang.

- **Minyak SARA untuk Asfalten (*SARA Oil for Asphaltenes*):** titik awal ini muncul jika paket Asfaltena (PC-SAFT) terpasang, dan titik awal ini dijelaskan di akhir bagian ini.

#### Properti Curah



<a id="fig:fluid-bulk"></a>
![<span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>Properti curah suatu fraksi plus.](images/screens_fluid/bulk.png)

*Gambar 2: <span id="fig:fluid-bulk" data-label="fig:fluid-bulk"></span>Properti curah suatu fraksi plus.*



Berikan setidaknya satu dari berat molekul, berat jenis, dan titik didih normal rata-rata fraksi plus. Makin banyak yang Anda berikan, makin baik pembagiannya; berat jenis adalah yang paling berguna, dan viskositas pada dua suhu membantu menentukan viskositas minyak. Jika Anda hanya memberikan titik didih, wisaya menyelesaikan berat molekul dan berat jenis setiap potongan secara bersamaan.

Distribusi dimulai pada berat molekul, berat jenis, dan titik didih senyawa teringan yang dapat dikandung fraksi plus, yaitu secara bawaan 80, 0.7 dan 333 K, yang sesuai untuk fraksi C7+. Analisis PNA fraksi tersebut bersifat opsional; jika Anda memberikannya, setiap pseudokomponen mendapat fraksi parafin, naftena, dan aromatik yang sama.

#### Kurva Distilasi



<a id="fig:fluid-curve"></a>
![<span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Kurva distilasi yang ditempelkan ke dalam wisaya.](images/screens_fluid/curve.png)

*Gambar 3: <span id="fig:fluid-curve" data-label="fig:fluid-curve"></span>Kurva distilasi yang ditempelkan ke dalam wisaya.*



Pilih kurva dan basis fraksi terdistilasi (volume cair, mol, atau massa), lalu ketik titik-titiknya. Anda juga dapat menempelkannya dengan **Tempel dari Papan Klip** (*Paste From the Clipboard*), misalnya dari spreadsheet, atau mengimpornya dari berkas XLSX, CSV, atau teks. Wisaya membaca judul kolom suatu berkas (Distilled, T, MW, SG, dan seterusnya, dengan satuan dalam tanda kurung, seperti pada “T (C)”); jika berkas tidak memiliki judul, wisaya membaca kolom-kolomnya menurut urutan tabel.

Kolom suhu wajib diisi, dan kolom lainnya bersifat opsional:

- **Berat molekul dan SG:** jika kurva memberikannya, wisaya menginterpolasinya di tengah setiap potongan alih-alih memperkirakannya. Kolom SG dapat memuat densitas pada 20 C (d20).

- **Viskositas 1 dan 2:** viskositas kinematik pada dua suhu yang diberikan di bawah tabel.

- **P, N, dan A:** analisis PNA titik-titik tersebut, yang diinterpolasi di tengah setiap potongan.

K Watson (*Watson K*) sampel mengonversi kurva D1160 dari 10 mmHg ke tekanan atmosfer. Berat molekul dan gravitasi API sampel bersifat opsional: jika Anda memberikannya, wisaya menskalakan berat molekul dan berat jenis potongan-potongan agar sampel memiliki nilai-nilai tersebut. Kurva EFV dikonversi menjadi D86 lalu menjadi TBP, dan konversi ini memerlukan berat jenis sampel, yang berasal dari gravitasi API, dari kolom SG, atau, jika keduanya tidak diberikan, dari nilai bawaan 0.85.

#### Fraksi Ringan dan Kontaminan



<a id="fig:fluid-lightends"></a>
![<span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>Fraksi ringan suatu minyak mentah.](images/screens_fluid/lightends.png)

*Gambar 4: <span id="fig:fluid-lightends" data-label="fig:fluid-lightends"></span>Fraksi ringan suatu minyak mentah.*



Assay minyak mentah melaporkan fraksi ringannya terpisah dari kurva distilasi: daftar pendek senyawa nyata, dari gas inert dan metana hingga pentana, masing-masing dengan fraksinya terhadap seluruh minyak mentah. Fraksi ringan hanya beberapa persen, tetapi fraksi ini menentukan bagian depan flash, sehingga minyak mentah yang dikarakterisasi hanya dari kurva tidak menghasilkan gas yang dihasilkan minyak mentah sebenarnya. Tambahkan satu baris per senyawa, dengan persentasenya terhadap seluruh fluida, dan pilih basis persentase tersebut (mol, massa, atau volume cair). Komposisi terdefinisi dari fraksi plus dimasukkan ke dalam daftar yang sama.

Jika kurva hanya mencakup material yang tersisa setelah fraksi ringan dipisahkan, pseudokomponen diskalakan turun ke bagian yang disisakan fraksi ringan untuknya. Jika kurva diukur pada seluruh minyak mentah, centang **Kurva mencakup fraksi ringan** (*The curve covers the light ends*), agar potongan-potongan dimulai di atas fraksi ringan dan material yang sama tidak dihitung dua kali; fraksi ringan kemudian harus dinyatakan pada basis kurva. Wisaya menolak senyawa yang mendidih di atas heptana, pseudokomponen, atau senyawa yang disebutkan dua kali, dan wisaya memperingatkan Anda tentang senyawa yang berada di antara pentana dan heptana.

Kontaminan seluruh fluida bersifat opsional: belerang, nitrogen dan belerang merkaptan, nikel, vanadium, besi dan natrium, residu karbon Conradson, asfaltena, serta bilangan asam total. Wisaya mendistribusikannya ke pseudokomponen menurut titik didih, dengan lebih banyak belerang dan logam di potongan berat dan lebih banyak merkaptan di potongan ringan. Operasi unit kilang membaca kontaminan ini, bersama dengan analisis PNA pseudokomponen. Tabel pseudokomponen juga menerima kontaminan seluruh fluida.

#### Potongan



<a id="fig:fluid-cuts"></a>
![<span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>Kurva TBP yang dicocokkan dan potongan-potongannya.](images/screens_fluid/cuts.png)

*Gambar 5: <span id="fig:fluid-cuts" data-label="fig:fluid-cuts"></span>Kurva TBP yang dicocokkan dan potongan-potongannya.*



Wisaya mengonversi kurva menjadi kurva TBP (Riazi untuk D86, Daubert untuk D2887, Wauquier dan Maxwell-Bonnell untuk D1160), mencocokkan polinomial melalui kurva tersebut, lalu memotongnya menjadi sejumlah potongan dengan rentang suhu yang sama atau pada suhu yang Anda berikan. Setiap potongan menjadi satu pseudokomponen pada titik didih tengahnya. Grafik menampilkan titik-titik hasil konversi, kurva yang dicocokkan, dan titik tengah setiap potongan.

#### Korelasi

Pilih korelasi yang memperkirakan properti pseudokomponen: berat molekul (Winn, Riazi, Lee-Kesler, atau Farah), berat jenis dan viskositas potongan jika kurva tidak memberikannya, suhu dan tekanan kritis (Riazi-Daubert, Riazi 2005, Lee-Kesler, Farah, Twu, atau metode Riazi berbobot PNA), serta faktor asentrik (Lee-Kesler atau Korsten). Korelasi yang sudah terpilih sesuai untuk sebagian besar fraksi minyak bumi. Korelasi Farah membaca titik kritis dari viskositas potongan, sehingga korelasi ini cocok untuk fraksi dengan viskositas terukur.

Wisaya juga dapat menyesuaikan faktor asentrik setiap pseudokomponen agar paket properti simulasi mereproduksi titik didihnya, dan parameter Rackett agar paket tersebut mereproduksi berat jenisnya. Wisaya selalu mencocokkan translasi volume persamaan Peng-Robinson dan Soave-Redlich-Kwong dengan berat jenis.

#### Tabel Pseudokomponen

Ketik, tempel, atau impor satu baris per pseudokomponen: namanya, fraksi molnya dalam fluida (opsional), dan setidaknya satu dari berat molekul, titik didih, dan berat jenis. Suhu dan tekanan kritis, faktor asentrik, dan analisis PNA bersifat opsional. Nilai yang diberikan suatu baris dipertahankan, dan korelasi memperkirakan nilai lainnya. Jika baris-baris tidak memberikan fraksi mol, aliran mendapat fraksi mol yang sama besar.

#### Polimer



<a id="fig:fluid-polymer"></a>
![<span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Potongan-potongan suatu polimer.](images/screens_fluid/polymer.png)

*Gambar 6: <span id="fig:fluid-polymer" data-label="fig:fluid-polymer"></span>Potongan-potongan suatu polimer.*



Untuk membagi polimer menjadi potongan, pilih polimer dasar (senyawa yang rumusnya diakhiri dengan n), massa molar rata-rata jumlahnya, polidispersitasnya, jumlah potongan, dan distribusinya (Schulz-Zimm atau log-normal). Potongan-potongan memakai nomor CAS yang sama dengan polimer dasar, sehingga PC-SAFT menggunakan kembali parameter segmennya, dan hanya massa molar, beserta jumlah segmen, yang berubah dari satu potongan ke potongan lain. Massa molar rata-rata jumlah dan rata-rata berat dari potongan-potongan sama dengan massa molar distribusi tersebut.

Untuk membangun kopolimer, pilih dua unit ulang, fraksi massa unit kedua, massa molar rata-rata jumlah kopolimer, dan urutannya (acak atau bergantian). Simulasi memerlukan paket properti PC-SAFT, dan tombol Selesai (*Finish*) memberikan komposisi dan urutan kopolimer ke setiap paket PC-SAFT di simulasi.

#### Tinjauan



<a id="fig:fluid-review"></a>
![<span id="fig:fluid-review" data-label="fig:fluid-review"></span>Pseudokomponen dari suatu kurva distilasi.](images/screens_fluid/review.png)

*Gambar 7: <span id="fig:fluid-review" data-label="fig:fluid-review"></span>Pseudokomponen dari suatu kurva distilasi.*



Tinjauan menampilkan pseudokomponen dengan fraksi mol, titik didih, berat jenis, berat molekul, titik kritis, faktor asentrik, dan viskositasnya, serta grafik fraksi mol terhadap titik didih. Untuk assay, pemeriksaan kualitas di bawah tabel membandingkan berat molekul, berat jenis, gravitasi API, titik didih, dan viskositas assay dengan nilai-nilai fluida hasil karakterisasi, dan pemeriksaan ini mencantumkan fraksi ringan. Untuk mengubah pseudokomponen, kembalilah ke data atau ke korelasi.

#### Gunakan Hasil



<a id="fig:fluid-use"></a>
![<span id="fig:fluid-use" data-label="fig:fluid-use"></span>Apa yang dilakukan tombol Selesai (<em>Finish</em>) terhadap pseudokomponen.](images/screens_fluid/use.png)

*Gambar 8: <span id="fig:fluid-use" data-label="fig:fluid-use"></span>Apa yang dilakukan tombol Selesai (<em>Finish</em>) terhadap pseudokomponen.*



Pilih apa yang dilakukan tombol Selesai terhadap pseudokomponen:

- **Tambahkan pseudokomponen ke simulasi (*Add the pseudocomponents to the simulation*):** pseudokomponen dan fraksi ringan masuk ke daftar senyawa simulasi dan ke setiap aliran material.

- **Tambahkan aliran material dengan fluida ini (*Add a material stream with the fluid*):** aliran baru membawa komposisi fluida, pada suhu, tekanan, dan laju alir massa yang Anda berikan, beserta kontaminan pseudokomponen.

- **Simpan assay di simulasi (*Save the assay in the simulation*):** assay menyimpan data, fraksi ringan, dan kontaminan, sehingga Anda dapat memulai lagi darinya dengan **Assay Tersimpan** (*Saved Assay*).

- **Simpan assay ke berkas (*Save the assay to a file*):** berkas assay (.dwasf) yang dapat dibuka oleh simulasi lain.

- **Tambahkan pseudokomponen ke basis data senyawa (XML) (*Add the pseudocomponents to a compound database (XML)*):** basis data pengguna yang dapat dimuat di pengaturan senyawa.

Pseudokomponen hanya tersedia di simulasi tempat pseudokomponen tersebut ditambahkan, kecuali jika Anda menambahkannya ke basis data senyawa.

#### Minyak SARA untuk Asfalten



<a id="fig:fluid-sara"></a>
![<span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>Minyak SARA dari paket Asfaltena (PC-SAFT).](images/screens_fluid/sara.png)

*Gambar 9: <span id="fig:fluid-sara" data-label="fig:fluid-sara"></span>Minyak SARA dari paket Asfaltena (PC-SAFT).*



Dengan paket Asfaltena (PC-SAFT) (Patreon, Premium+), wisaya mengarakterisasi minyak dari komposisi gasnya dan analisis SARA minyak tangki timbunnya, seperti yang dijelaskan di bab paket tersebut. Senyawa ringan berasal dari daftar senyawa simulasi, jadi tambahkan senyawa-senyawa itu di sana terlebih dahulu. Berikan komposisi gas fluida hidup, atau komposisi gas separator beserta rasio gas/minyak, kandungan saturat, aromatik, resin, dan asfaltena minyak tangki timbun, massa molarnya dan, secara opsional, densitasnya, serta data asfaltena. Langkah kedua menampilkan pseudokomponen dan parameter PC-SAFT-nya. Tombol Selesai (*Finish*) menambahkan pseudokomponen ke simulasi, menambahkan paket Asfaltena (PC-SAFT) jika simulasi belum memilikinya, dan menambahkan aliran minyak hidup jika Anda memberikan namanya. Anda juga dapat memulai dari berkas kasus asfaltena (.dwasph).

