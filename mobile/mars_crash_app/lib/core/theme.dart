import 'package:flutter/material.dart';
import 'package:google_fonts/google_fonts.dart';

class CrColors {
  // Brand
  static const accent = Color(0xFF2F5A3C);
  static const deep = Color(0xFF1C3A26);
  static const deepRaised = Color(0xFF2C4D36);
  static const mint = Color(0xFFCFE0C8);
  static const accentSoft = Color(0xFFE5EDE0);

  // Surfaces & text
  static const surface = Color(0xFFF4F7F1);
  static const field = Color(0xFFF1F4EE);
  static const segment = Color(0xFFE7ECE2);
  static const stroke = Color(0xFFD6DED0);
  static const divider = Color(0xFFE4E9DF);
  static const ink = Color(0xFF17211A);
  static const label = Color(0xFF4C5647);
  static const muted = Color(0xFF5E6858);

  // Status
  static const warning = Color(0xFFB45309);
  static const amberInk = Color(0xFF8A4A08);
  static const amberSoft = Color(0xFFFDF1E3);
  static const danger = Color(0xFF9B2C22);
  static const slate = Color(0xFF475569);

  // Scanner
  static const scanBg = Color(0xFF0E1510);
  static const scanGreen = Color(0xFF8FD19E);

  // Legacy names still used in places
  static const accentDark = deep;
  static const paperDeep = Color(0xFFD2DDC6);
  static const line = Color(0xFFC2CFB4);
  static const boxBorder = Color(0xFF8D9A82);
}

/// Space Grotesk for MARS IDs, registrations and codes.
TextStyle mono({double size = 15, FontWeight weight = FontWeight.w700, Color color = CrColors.ink}) =>
    GoogleFonts.spaceGrotesk(fontSize: size, fontWeight: weight, color: color);

class AppTheme {
  static ThemeData get light {
    final scheme = ColorScheme.fromSeed(
      seedColor: CrColors.accent,
      primary: CrColors.accent,
      error: CrColors.danger,
      surface: CrColors.surface,
    );
    final base = ThemeData(useMaterial3: true, colorScheme: scheme);

    OutlineInputBorder border(Color c, [double w = 1]) => OutlineInputBorder(
          borderRadius: BorderRadius.circular(14),
          borderSide: BorderSide(color: c, width: w),
        );

    return base.copyWith(
      scaffoldBackgroundColor: CrColors.surface,
            textTheme: base.textTheme.apply(
        fontFamily: GoogleFonts.inter().fontFamily,
        bodyColor: CrColors.ink,
        displayColor: CrColors.ink,
      ),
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
          minimumSize: const Size.fromHeight(56),
          textStyle: GoogleFonts.inter(fontSize: 16, fontWeight: FontWeight.w600),
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          foregroundColor: CrColors.ink,
          minimumSize: const Size(56, 56),
          side: const BorderSide(color: CrColors.stroke, width: 1.5),
          textStyle: GoogleFonts.inter(fontSize: 15, fontWeight: FontWeight.w600),
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          foregroundColor: CrColors.accent,
          textStyle: GoogleFonts.inter(fontWeight: FontWeight.w600),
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
