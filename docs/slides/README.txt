Hotel CRM - Slide bao cao (Beamer)

Ban trinh bay L2 (01/12/2026, 20 phut): bo slide gop, TV1 va TV2 da chot
  l2/HotelCRM_L2_gop.tex        Mot slide cho moi chu de (mot BFD, mot ERD, mot so do lop...), khong nhan [TV1]/[TV2];
                                19 slide chinh + phu luc, 30 trang. Tu danh gia o phu luc: 7,2/10.
  Anh lay tu img/v2/ va ../analysis/diagrams/ (\graphicspath trong file).
  Bien dich: cd l2 && xelatex HotelCRM_L2_gop.tex (2 lan).

Ban nop L2 (30/11/2026, phan tich thiet ke P1, thiet ke v2) - giu de tham khao, khong dung de trinh bay
  HotelCRM_Slides.tex      File chinh (theme Madrid theo mau lop, xelatex + polyglossia, font Latin Modern / Consolas)
  v2/s0-tongquan-tv1.tex   Tong quan            [TV1]
  v2/s1-khaosat-tv1.tex    Khao sat phan TV1    [TV1]
  v2/s1-khaosat-tv2.tex    Khao sat phan TV2    [TV2]
  v2/s2-phantich-tv1.tex   Phan tich phan TV1   [TV1]
  v2/s2-phantich-tv2.tex   Phan tich phan TV2   [TV2]
  v2/s3-thietke-tv1.tex    Thiet ke phan TV1    [TV1]
  v2/s3-thietke-tv2.tex    Thiet ke phan TV2    [TV2]
  v2/s4-kiemthu-tv1.tex    Kiem thu phan TV1    [TV1]
  v2/s4-kiemthu-tv2.tex    Kiem thu phan TV2    [TV2]
  v2/s5-tudanhgia.tex      Tu danh gia lan 2    [chung; TV2 viet ban dau]
  v2/a-phuluc-tv2.tex      Phu luc phan TV2     [TV2] (sau slide cam on; de tra loi cau hoi, khong trinh bay)
  v2/a-phuluc-chung.tex    Phu luc chung        [chung] (dinh muc N2, Git va ke hoach)
  img/v2/                  Anh trang web TV2 (chup tu nhanh trang, du lieu mau)
  Moi nguoi chi sua file cua minh. File *-tv1.tex hien la khung \todoframe cho TV1 dien.
  Thoi luong trinh bay 15 phut cho 2 nguoi, gom ca gioi thieu web: phan chinh moi nguoi khoang 8-10 slide, chi tiet dua vao phu luc
  (TV1 tao v2/a-phuluc-tv1.tex va them \input sau \appendix trong file chinh neu can).
  Checklist_BTL_HTTTQL_v2026_TuDanhGia_L2.xlsx   Tu danh gia lan 2: cot minh chung [TV2] da dien;
                                                 diem chu (cot E) de trong cho hai nguoi cham chung.

Ban cu: L1 (19/11/2026, thiet ke v1) - giu de tham khao
  HotelCRM_Slides_L1.tex, sec1-khaosat.tex ... sec6-tudanhgia.tex, img/
  Checklist_BTL_HTTTQL_v2026_TuDanhGia_L1.xlsx

Bien dich (chay 2 lan; may TV2 co MiKTeX):
  xelatex HotelCRM_Slides.tex
  xelatex HotelCRM_Slides.tex
File .pdf, .aux, .log ... khong dua len git.
