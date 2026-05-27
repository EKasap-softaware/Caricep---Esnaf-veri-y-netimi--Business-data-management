class User {
  final int id;
  final String username;
  final String email;
  final String fullName;
  final String? phone;
  final String? profileImage;
  final String? businessType;
  final DateTime createdAt;
  final DateTime? lastLogin;
  final bool isActive;

  User({
    required this.id,
    required this.username,
    required this.email,
    required this.fullName,
    this.phone,
    this.profileImage,
    this.businessType,
    required this.createdAt,
    this.lastLogin,
    required this.isActive,
  });

  factory User.fromJson(Map<String, dynamic> json) {
    return User(
      id: json['id'] as int,
      username: json['username'] as String,
      email: json['email'] as String,
      fullName: json['fullName'] as String,
      phone: json['phone'] as String?,
      profileImage: json['profileImage'] as String?,
      businessType: json['businessType'] as String?,
      createdAt: DateTime.parse(json['createdAt'] as String),
      lastLogin: json['lastLogin'] != null 
          ? DateTime.parse(json['lastLogin'] as String) 
          : null,
      isActive: json['isActive'] as bool,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'username': username,
      'email': email,
      'fullName': fullName,
      'phone': phone,
      'profileImage': profileImage,
      'businessType': businessType,
      'createdAt': createdAt.toIso8601String(),
      'lastLogin': lastLogin?.toIso8601String(),
      'isActive': isActive,
    };
  }
}

class Ledger {
  final int id;
  final int userId;
  final String name;
  final String? description;
  final String? color;
  final DateTime createdAt;
  final bool isActive;
  final int contactCount;
  final double totalDebt;
  final double totalCredit;
  final double netBalance;

  Ledger({
    required this.id,
    required this.userId,
    required this.name,
    this.description,
    this.color,
    required this.createdAt,
    required this.isActive,
    required this.contactCount,
    required this.totalDebt,
    required this.totalCredit,
    required this.netBalance,
  });

  factory Ledger.fromJson(Map<String, dynamic> json) {
    return Ledger(
      id: json['id'] as int,
      userId: json['userId'] as int,
      name: json['name'] as String,
      description: json['description'] as String?,
      color: json['color'] as String?,
      createdAt: DateTime.parse(json['createdAt'] as String),
      isActive: json['isActive'] as bool,
      contactCount: json['contactCount'] as int? ?? 0,
      totalDebt: (json['totalDebt'] as num?)?.toDouble() ?? 0.0,
      totalCredit: (json['totalCredit'] as num?)?.toDouble() ?? 0.0,
      netBalance: (json['netBalance'] as num?)?.toDouble() ?? 0.0,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'userId': userId,
      'name': name,
      'description': description,
      'color': color,
      'createdAt': createdAt.toIso8601String(),
      'isActive': isActive,
      'contactCount': contactCount,
      'totalDebt': totalDebt,
      'totalCredit': totalCredit,
      'netBalance': netBalance,
    };
  }
}

class Contact {
  final int id;
  final int ledgerId;
  final String name;
  final String? phone;
  final String? email;
  final String? address;
  final double totalDebt;
  final double totalCredit;
  final double balance;
  final String balanceStatus;
  final DateTime createdAt;
  final DateTime? lastTransaction;

  Contact({
    required this.id,
    required this.ledgerId,
    required this.name,
    this.phone,
    this.email,
    this.address,
    required this.totalDebt,
    required this.totalCredit,
    required this.balance,
    required this.balanceStatus,
    required this.createdAt,
    this.lastTransaction,
  });

  factory Contact.fromJson(Map<String, dynamic> json) {
    return Contact(
      id: json['id'] as int,
      ledgerId: json['ledgerId'] as int,
      name: json['name'] as String,
      phone: json['phone'] as String?,
      email: json['email'] as String?,
      address: json['address'] as String?,
      totalDebt: (json['totalDebt'] as num?)?.toDouble() ?? 0.0,
      totalCredit: (json['totalCredit'] as num?)?.toDouble() ?? 0.0,
      balance: (json['balance'] as num?)?.toDouble() ?? 0.0,
      balanceStatus: json['balanceStatus'] as String? ?? '',
      createdAt: DateTime.parse(json['createdAt'] as String),
      lastTransaction: json['lastTransaction'] != null
          ? DateTime.parse(json['lastTransaction'] as String)
          : null,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'ledgerId': ledgerId,
      'name': name,
      'phone': phone,
      'email': email,
      'address': address,
      'totalDebt': totalDebt,
      'totalCredit': totalCredit,
      'balance': balance,
      'balanceStatus': balanceStatus,
      'createdAt': createdAt.toIso8601String(),
      'lastTransaction': lastTransaction?.toIso8601String(),
    };
  }
}

class Transaction {
  final int id;
  final int ledgerId;
  final int contactId;
  final String contactName;
  final String type;
  final String? description;
  final double amount;
  final DateTime transactionDate;
  final DateTime createdAt;
  final String? referenceNumber;
  final bool isPaid;

  Transaction({
    required this.id,
    required this.ledgerId,
    required this.contactId,
    required this.contactName,
    required this.type,
    this.description,
    required this.amount,
    required this.transactionDate,
    required this.createdAt,
    this.referenceNumber,
    required this.isPaid,
  });

  factory Transaction.fromJson(Map<String, dynamic> json) {
    return Transaction(
      id: json['id'] as int,
      ledgerId: json['ledgerId'] as int,
      contactId: json['contactId'] as int,
      contactName: json['contactName'] as String,
      type: json['type'] as String,
      description: json['description'] as String?,
      amount: (json['amount'] as num?)?.toDouble() ?? 0.0,
      transactionDate: DateTime.parse(json['transactionDate'] as String),
      createdAt: DateTime.parse(json['createdAt'] as String),
      referenceNumber: json['referenceNumber'] as String?,
      isPaid: json['isPaid'] as bool? ?? false,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'ledgerId': ledgerId,
      'contactId': contactId,
      'contactName': contactName,
      'type': type,
      'description': description,
      'amount': amount,
      'transactionDate': transactionDate.toIso8601String(),
      'createdAt': createdAt.toIso8601String(),
      'referenceNumber': referenceNumber,
      'isPaid': isPaid,
    };
  }
}

class ApiResponse<T> {
  final bool success;
  final String message;
  final T? data;
  final int? statusCode;

  ApiResponse({
    required this.success,
    required this.message,
    this.data,
    this.statusCode,
  });

  factory ApiResponse.fromJson(Map<String, dynamic> json, T Function(dynamic) fromJsonT) {
    return ApiResponse<T>(
      success: json['success'] as bool,
      message: json['message'] as String,
      data: json['data'] != null ? fromJsonT(json['data']) : null,
      statusCode: json['statusCode'] as int?,
    );
  }
}
