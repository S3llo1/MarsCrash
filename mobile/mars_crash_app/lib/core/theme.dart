import 'package:flutter/material.dart';

class CrColors {
  // CR1 paper family
  static const paper = Color(0xFFDFE7D6);
  static const paperDeep = Color(0xFFD2DDC6);
  static const tan = Color(0xFFF0E4C8);
  static const line = Color(0xFFC2CFB4);
  static const boxBorder = Color(0xFF8D9A82);

  // Brand
  static const accent = Color(0xFF2F5A3C);
  static const accentDark = Color(0xFF1C3A26);
  static const accentSoft = Color(0xFFE5EDE0);

  // Surfaces & text
  static const surface = Color(0xFFF4F7F1);
  static const field = Color(0xFFF1F4EE);
  static const ink = Color(0xFF17211A);
  static const muted = Color(0xFF66705F);

  // Status
  static const danger = Color(0xFF9B2C22);
  static const warning = Color(0xFFB45309);
  static const slate = Color(0xFF475569);
}

class AppTheme {
  static ThemeData get light {
    final scheme = ColorScheme.fromSeed(
      seedColor: CrColors.accent,
      primary: CrColors.accent,
      error: CrColors.danger,
      surface: CrColors.surface,
    );

    OutlineInputBorder border(Color c, [double w = 1]) => OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: BorderSide(color: c, width: w),
        );

    final base = ThemeData(useMaterial3: true, colorScheme: scheme);

    return base.copyWith(
      scaffoldBackgroundColor: CrColors.surface,
      textTheme: base.textTheme.apply(bodyColor: CrColors.ink, displayColor: CrColors.ink),
      appBarTheme: const AppBarTheme(
        backgroundColor: Colors.transparent,
        foregroundColor: CrColors.ink,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: CrColors.field,
        contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 16),
        border: border(Colors.transparent),
        enabledBorder: border(Colors.transparent),
        focusedBorder: border(CrColors.accent, 1.6),
        errorBorder: border(CrColors.danger),
        focusedErrorBorder: border(CrColors.danger, 1.6),
        labelStyle: const TextStyle(color: CrColors.muted),
        prefixIconColor: CrColors.muted,
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          backgroundColor: CrColors.accent,
          foregroundColor: Colors.white,
          minimumSize: const Size.fromHeight(52),
          textStyle: const TextStyle(fontSize: 16, fontWeight: FontWeight.w600),
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          foregroundColor: CrColors.accent,
          textStyle: const TextStyle(fontWeight: FontWeight.w600),
        ),
      ),
      snackBarTheme: SnackBarThemeData(
        behavior: SnackBarBehavior.floating,
        backgroundColor: CrColors.ink,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
      ),
      bottomSheetTheme: const BottomSheetThemeData(
        backgroundColor: Colors.white,
        surfaceTintColor: Colors.transparent,
        showDragHandle: true,
      ),
    );
  }
}
