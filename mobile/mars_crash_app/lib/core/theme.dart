import 'package:flutter/material.dart';

class CrColors {
  static const paper = Color(0xFFDFE7D6);
  static const paperDeep = Color(0xFFD2DDC6);
  static const tan = Color(0xFFF0E4C8);
  static const line = Color(0xFFC2CFB4);
  static const accent = Color(0xFF2F5A3C);
  static const boxBorder = Color(0xFF8D9A82);
  static const ink = Color(0xFF1F2A1F);
  static const danger = Color(0xFF9B2C22);
  static const warning = Color(0xFFB45309);
}

class AppTheme {
  static ThemeData get light {
    final scheme = ColorScheme.fromSeed(
      seedColor: CrColors.accent,
      primary: CrColors.accent,
      error: CrColors.danger,
      surface: CrColors.paper,
    );

    OutlineInputBorder border(Color c, [double w = 1]) => OutlineInputBorder(
          borderRadius: BorderRadius.circular(4),
          borderSide: BorderSide(color: c, width: w),
        );

    return ThemeData(
      useMaterial3: true,
      colorScheme: scheme,
      scaffoldBackgroundColor: CrColors.paper,
      appBarTheme: const AppBarTheme(
        backgroundColor: CrColors.accent,
        foregroundColor: Colors.white,
        elevation: 0,
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: Colors.white,
        border: border(CrColors.boxBorder),
        enabledBorder: border(CrColors.boxBorder),
        focusedBorder: border(CrColors.accent, 2),
        errorBorder: border(CrColors.danger),
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          backgroundColor: CrColors.accent,
          minimumSize: const Size.fromHeight(48),
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(6)),
        ),
      ),
    );
  }
}