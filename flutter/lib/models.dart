Map<String, dynamic> _asMap(Object? value) =>
    (value as Map).cast<String, dynamic>();

List<dynamic> _asList(Object? value) => value is List ? value : const [];

int _toInt(Object? value) {
  if (value is int) {
    return value;
  }
  if (value is num) {
    return value.toInt();
  }
  return int.tryParse('$value') ?? 0;
}

double _toDouble(Object? value) {
  if (value is double) {
    return value;
  }
  if (value is num) {
    return value.toDouble();
  }
  return double.tryParse('$value'.replaceAll(',', '.')) ?? 0;
}

DateTime? _toDateTimeOrNull(Object? value) {
  if (value == null || '$value'.isEmpty) {
    return null;
  }
  return DateTime.tryParse('$value')?.toLocal();
}

DateTime _toDateTime(Object? value) {
  return _toDateTimeOrNull(value) ?? DateTime.now();
}

class ApiEnvelope<T> {
  ApiEnvelope({
    required this.success,
    required this.message,
    required this.data,
    required this.statusCode,
  });

  final bool success;
  final String message;
  final T? data;
  final int statusCode;

  factory ApiEnvelope.fromJson(
    Map<String, dynamic> json,
    T Function(Object? raw) decoder,
  ) {
    return ApiEnvelope<T>(
      success: json['Success'] == true,
      message: (json['Message'] ?? '').toString(),
      data: json['Data'] == null ? null : decoder(json['Data']),
      statusCode: _toInt(json['StatusCode']),
    );
  }
}

class UserSession {
  UserSession({
    required this.userId,
    required this.username,
    required this.role,
  });

  final int userId;
  final String username;
  final String role;

  bool get isAdmin => role == 'Admin';

  factory UserSession.fromJson(Map<String, dynamic> json) {
    return UserSession(
      userId: _toInt(json['UserId']),
      username: (json['Username'] ?? '').toString(),
      role: (json['Role'] ?? 'User').toString(),
    );
  }
}

class ReadyProduct {
  ReadyProduct({
    required this.name,
    required this.unit,
  });

  final String name;
  final String unit;

  factory ReadyProduct.fromJson(Map<String, dynamic> json) {
    return ReadyProduct(
      name: (json['Name'] ?? '').toString(),
      unit: (json['Unit'] ?? 'Adet').toString(),
    );
  }
}

class AuditLogEntry {
  AuditLogEntry({
    required this.id,
    required this.entityName,
    required this.actionType,
    required this.description,
    required this.userName,
    required this.createdAt,
  });

  final int id;
  final String entityName;
  final String actionType;
  final String description;
  final String? userName;
  final DateTime createdAt;

  factory AuditLogEntry.fromJson(Map<String, dynamic> json) {
    return AuditLogEntry(
      id: _toInt(json['Id']),
      entityName: (json['EntityName'] ?? '').toString(),
      actionType: (json['ActionType'] ?? '').toString(),
      description: (json['Description'] ?? '').toString(),
      userName: json['UserName']?.toString(),
      createdAt: _toDateTime(json['CreatedAt']),
    );
  }
}

class TransactionListItem {
  TransactionListItem({
    required this.id,
    required this.cariId,
    required this.cariAd,
    required this.islemTuru,
    required this.displayText,
    required this.tutar,
    required this.tarih,
  });

  final int id;
  final int cariId;
  final String cariAd;
  final String islemTuru;
  final String displayText;
  final double tutar;
  final DateTime tarih;

  factory TransactionListItem.fromJson(Map<String, dynamic> json) {
    return TransactionListItem(
      id: _toInt(json['Id']),
      cariId: _toInt(json['CariId']),
      cariAd: (json['CariAd'] ?? '').toString(),
      islemTuru: (json['IslemTuru'] ?? '').toString(),
      displayText: (json['DisplayText'] ?? '').toString(),
      tutar: _toDouble(json['Tutar']),
      tarih: _toDateTime(json['Tarih']),
    );
  }
}

class TransactionDetail {
  TransactionDetail({
    required this.id,
    required this.cariId,
    required this.islemTuru,
    required this.urunCinsi,
    required this.birim,
    required this.miktar,
    required this.birimFiyat,
    required this.tutar,
    required this.aciklama,
    required this.vadeTarihi,
    required this.tarih,
    required this.runningBalance,
  });

  final int id;
  final int cariId;
  final String islemTuru;
  final String? urunCinsi;
  final String? birim;
  final double miktar;
  final double birimFiyat;
  final double tutar;
  final String? aciklama;
  final DateTime? vadeTarihi;
  final DateTime tarih;
  final double runningBalance;

  factory TransactionDetail.fromJson(Map<String, dynamic> json) {
    return TransactionDetail(
      id: _toInt(json['Id']),
      cariId: _toInt(json['CariId']),
      islemTuru: (json['IslemTuru'] ?? '').toString(),
      urunCinsi: json['UrunCinsi']?.toString(),
      birim: json['Birim']?.toString(),
      miktar: _toDouble(json['Miktar']),
      birimFiyat: _toDouble(json['BirimFiyat']),
      tutar: _toDouble(json['Tutar']),
      aciklama: json['Aciklama']?.toString(),
      vadeTarihi: _toDateTimeOrNull(json['VadeTarihi']),
      tarih: _toDateTime(json['Tarih']),
      runningBalance: _toDouble(json['RunningBalance']),
    );
  }
}

class CariListItem {
  CariListItem({
    required this.id,
    required this.tip,
    required this.ad,
    required this.telefon,
    required this.adres,
    required this.borc,
    required this.alacak,
    required this.bakiye,
    required this.kayitTarihi,
  });

  final int id;
  final String tip;
  final String ad;
  final String? telefon;
  final String? adres;
  final double borc;
  final double alacak;
  final double bakiye;
  final DateTime kayitTarihi;

  factory CariListItem.fromJson(Map<String, dynamic> json) {
    return CariListItem(
      id: _toInt(json['Id']),
      tip: (json['Tip'] ?? '').toString(),
      ad: (json['Ad'] ?? '').toString(),
      telefon: json['Telefon']?.toString(),
      adres: json['Adres']?.toString(),
      borc: _toDouble(json['Borc']),
      alacak: _toDouble(json['Alacak']),
      bakiye: _toDouble(json['Bakiye']),
      kayitTarihi: _toDateTime(json['KayitTarihi']),
    );
  }
}

class CariDetailData {
  CariDetailData({
    required this.cari,
    required this.islemler,
    required this.hazirKalemler,
    required this.birimler,
  });

  final CariListItem cari;
  final List<TransactionDetail> islemler;
  final List<ReadyProduct> hazirKalemler;
  final List<String> birimler;

  factory CariDetailData.fromJson(Map<String, dynamic> json) {
    return CariDetailData(
      cari: CariListItem.fromJson(_asMap(json['Cari'])),
      islemler: _asList(json['Islemler'])
          .map((item) => TransactionDetail.fromJson(_asMap(item)))
          .toList(),
      hazirKalemler: _asList(json['HazirKalemler'])
          .map((item) => ReadyProduct.fromJson(_asMap(item)))
          .toList(),
      birimler: _asList(json['Birimler']).map((item) => '$item').toList(),
    );
  }
}

class PaymentEvent {
  PaymentEvent({
    required this.id,
    required this.cariId,
    required this.cariAd,
    required this.title,
    required this.detail,
    required this.date,
    required this.amount,
    required this.eventType,
    required this.status,
  });

  final int id;
  final int cariId;
  final String cariAd;
  final String title;
  final String detail;
  final DateTime date;
  final double amount;
  final String eventType;
  final String status;

  factory PaymentEvent.fromJson(Map<String, dynamic> json) {
    return PaymentEvent(
      id: _toInt(json['Id']),
      cariId: _toInt(json['CariId']),
      cariAd: (json['CariAd'] ?? '').toString(),
      title: (json['Title'] ?? '').toString(),
      detail: (json['Detail'] ?? '').toString(),
      date: _toDateTime(json['Date']),
      amount: _toDouble(json['Amount']),
      eventType: (json['EventType'] ?? '').toString(),
      status: (json['Status'] ?? '').toString(),
    );
  }
}

class DashboardData {
  DashboardData({
    required this.bireyselAlacak,
    required this.kurumsalAlacak,
    required this.tedarikciBorc,
    required this.toplamCari,
    required this.toplamAlacak,
    required this.netDurum,
    required this.sonIslemler,
    required this.sonCrudIslemleri,
    required this.yaklasanOdemeler,
  });

  final double bireyselAlacak;
  final double kurumsalAlacak;
  final double tedarikciBorc;
  final int toplamCari;
  final double toplamAlacak;
  final double netDurum;
  final List<TransactionListItem> sonIslemler;
  final List<AuditLogEntry> sonCrudIslemleri;
  final List<PaymentEvent> yaklasanOdemeler;

  factory DashboardData.fromJson(Map<String, dynamic> json) {
    return DashboardData(
      bireyselAlacak: _toDouble(json['BireyselAlacak']),
      kurumsalAlacak: _toDouble(json['KurumsalAlacak']),
      tedarikciBorc: _toDouble(json['TedarikciBorc']),
      toplamCari: _toInt(json['ToplamCari']),
      toplamAlacak: _toDouble(json['ToplamAlacak']),
      netDurum: _toDouble(json['NetDurum']),
      sonIslemler: _asList(json['SonIslemler'])
          .map((item) => TransactionListItem.fromJson(_asMap(item)))
          .toList(),
      sonCrudIslemleri: _asList(json['SonCrudIslemleri'])
          .map((item) => AuditLogEntry.fromJson(_asMap(item)))
          .toList(),
      yaklasanOdemeler: _asList(json['YaklasanOdemeler'])
          .map((item) => PaymentEvent.fromJson(_asMap(item)))
          .toList(),
    );
  }
}

class ExpenseItem {
  ExpenseItem({
    required this.id,
    required this.tur,
    required this.aciklama,
    required this.tutar,
    required this.tarih,
  });

  final int id;
  final String tur;
  final String aciklama;
  final double tutar;
  final DateTime tarih;

  factory ExpenseItem.fromJson(Map<String, dynamic> json) {
    return ExpenseItem(
      id: _toInt(json['Id']),
      tur: (json['Tur'] ?? '').toString(),
      aciklama: (json['Aciklama'] ?? '').toString(),
      tutar: _toDouble(json['Tutar']),
      tarih: _toDateTime(json['Tarih']),
    );
  }
}

class ExpenseSummary {
  ExpenseSummary({
    required this.gunluk,
    required this.aylik,
    required this.yillik,
    required this.giderler,
  });

  final double gunluk;
  final double aylik;
  final double yillik;
  final List<ExpenseItem> giderler;

  factory ExpenseSummary.fromJson(Map<String, dynamic> json) {
    return ExpenseSummary(
      gunluk: _toDouble(json['Gunluk']),
      aylik: _toDouble(json['Aylik']),
      yillik: _toDouble(json['Yillik']),
      giderler: _asList(json['Giderler'])
          .map((item) => ExpenseItem.fromJson(_asMap(item)))
          .toList(),
    );
  }
}

class PaymentCalendarData {
  PaymentCalendarData({
    required this.year,
    required this.month,
    required this.monthLabel,
    required this.plannedThisMonthTotal,
    required this.paidThisMonthTotal,
    required this.overdueTotal,
    required this.upcomingWeekTotal,
    required this.events,
    required this.upcomingPayments,
    required this.overduePayments,
    required this.recentPayments,
  });

  final int year;
  final int month;
  final String monthLabel;
  final double plannedThisMonthTotal;
  final double paidThisMonthTotal;
  final double overdueTotal;
  final double upcomingWeekTotal;
  final List<PaymentEvent> events;
  final List<PaymentEvent> upcomingPayments;
  final List<PaymentEvent> overduePayments;
  final List<PaymentEvent> recentPayments;

  factory PaymentCalendarData.fromJson(Map<String, dynamic> json) {
    return PaymentCalendarData(
      year: _toInt(json['Year']),
      month: _toInt(json['Month']),
      monthLabel: (json['MonthLabel'] ?? '').toString(),
      plannedThisMonthTotal: _toDouble(json['PlannedThisMonthTotal']),
      paidThisMonthTotal: _toDouble(json['PaidThisMonthTotal']),
      overdueTotal: _toDouble(json['OverdueTotal']),
      upcomingWeekTotal: _toDouble(json['UpcomingWeekTotal']),
      events: _asList(json['Events'])
          .map((item) => PaymentEvent.fromJson(_asMap(item)))
          .toList(),
      upcomingPayments: _asList(json['UpcomingPayments'])
          .map((item) => PaymentEvent.fromJson(_asMap(item)))
          .toList(),
      overduePayments: _asList(json['OverduePayments'])
          .map((item) => PaymentEvent.fromJson(_asMap(item)))
          .toList(),
      recentPayments: _asList(json['RecentPayments'])
          .map((item) => PaymentEvent.fromJson(_asMap(item)))
          .toList(),
    );
  }
}

class CategoryReportGroup {
  CategoryReportGroup({
    required this.kategori,
    required this.cariSayisi,
    required this.toplamBorc,
    required this.toplamAlacak,
    required this.netBakiye,
    required this.cariler,
  });

  final String kategori;
  final int cariSayisi;
  final double toplamBorc;
  final double toplamAlacak;
  final double netBakiye;
  final List<CariListItem> cariler;

  factory CategoryReportGroup.fromJson(Map<String, dynamic> json) {
    return CategoryReportGroup(
      kategori: (json['Kategori'] ?? '').toString(),
      cariSayisi: _toInt(json['CariSayisi']),
      toplamBorc: _toDouble(json['ToplamBorc']),
      toplamAlacak: _toDouble(json['ToplamAlacak']),
      netBakiye: _toDouble(json['NetBakiye']),
      cariler: _asList(json['Cariler'])
          .map((item) => CariListItem.fromJson(_asMap(item)))
          .toList(),
    );
  }
}

class CategoryReportData {
  CategoryReportData({
    required this.toplamCariSayisi,
    required this.toplamBorc,
    required this.toplamAlacak,
    required this.netBakiye,
    required this.kategoriler,
  });

  final int toplamCariSayisi;
  final double toplamBorc;
  final double toplamAlacak;
  final double netBakiye;
  final List<CategoryReportGroup> kategoriler;

  factory CategoryReportData.fromJson(Map<String, dynamic> json) {
    return CategoryReportData(
      toplamCariSayisi: _toInt(json['ToplamCariSayisi']),
      toplamBorc: _toDouble(json['ToplamBorc']),
      toplamAlacak: _toDouble(json['ToplamAlacak']),
      netBakiye: _toDouble(json['NetBakiye']),
      kategoriler: _asList(json['Kategoriler'])
          .map((item) => CategoryReportGroup.fromJson(_asMap(item)))
          .toList(),
    );
  }
}

class AdminUser {
  AdminUser({
    required this.id,
    required this.username,
    required this.role,
    required this.isCurrentUser,
  });

  final int id;
  final String username;
  final String role;
  final bool isCurrentUser;

  bool get isAdmin => role == 'Admin';

  factory AdminUser.fromJson(Map<String, dynamic> json) {
    return AdminUser(
      id: _toInt(json['Id']),
      username: (json['Username'] ?? '').toString(),
      role: (json['Role'] ?? 'User').toString(),
      isCurrentUser: json['IsCurrentUser'] == true,
    );
  }
}
