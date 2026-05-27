import 'package:flutter/material.dart';
import 'package:intl/intl.dart';

class AppFormatters {
  static final NumberFormat _money = NumberFormat.currency(
    locale: 'tr_TR',
    symbol: 'TL',
    decimalDigits: 2,
  );

  static final DateFormat _date = DateFormat('dd.MM.yyyy', 'tr_TR');
  static final DateFormat _dateTime = DateFormat('dd.MM.yyyy HH:mm', 'tr_TR');
  static final DateFormat _month = DateFormat('MMMM yyyy', 'tr_TR');

  static String money(num value) => _money.format(value);

  static String date(DateTime value) => _date.format(value);

  static String dateTime(DateTime value) => _dateTime.format(value);

  static String month(DateTime value) => _month.format(value);

  static Color balanceColor(num value) {
    return value >= 0 ? const Color(0xFFC15D4A) : const Color(0xFF2E8B57);
  }
}
