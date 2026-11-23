import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/api_error.dart';
import 'auth_card.dart';
import 'auth_controller.dart';

class VerifyOtpScreen extends ConsumerStatefulWidget {
  const VerifyOtpScreen({super.key, required this.identifier});
  final String identifier;

  @override
  ConsumerState<VerifyOtpScreen> createState() => _VerifyOtpScreenState();
}

class _VerifyOtpScreenState extends ConsumerState<VerifyOtpScreen> {
  final _formKey = GlobalKey<FormState>();
  late final _idCtrl = TextEditingController(text: widget.identifier);
  final _otpCtrl = TextEditingController();
  final _pwCtrl = TextEditingController();
  bool _busy = false;
  bool _needsPassword = false; // set when the API answers PasswordRequired
  String? _error;

  @override
  void dispose() {
    _idCtrl.dispose();
    _otpCtrl.dispose();
    _pwCtrl.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() {
      _busy = true;
      _error = null;
    });

    try {
      await ref.read(authProvider.notifier).verifyOtp(
            _idCtrl.text.trim(),
            _otpCtrl.text.trim(),
            newPassword: _needsPassword ? _pwCtrl.text : null,
          );
    } on ApiException catch (e) {
      if (!mounted) return;
      setState(() {
        if (e.code == 'PasswordRequired') {
          _needsPassword = true;
          _error = 'Choose a password to finish activating your account.';
        } else {
          _error = e.message;
        }
      });
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return AuthCard(
      title: 'Activate account',
      subtitle: 'Enter the 6-digit code sent to your email or cellphone.',
      child: Form(
        key: _formKey,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (_error != null) ErrorBanner(_error!),
            TextFormField(
              controller: _idCtrl,
              enabled: !_busy,
              decoration: const InputDecoration(labelText: 'ID number or email', prefixIcon: Icon(Icons.badge_outlined)),
              validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
            ),
            const SizedBox(height: 14),
            TextFormField(
              controller: _otpCtrl,
              enabled: !_busy,
              keyboardType: TextInputType.number,
              maxLength: 6,
              inputFormatters: [FilteringTextInputFormatter.digitsOnly],
              style: const TextStyle(fontSize: 22, letterSpacing: 10, fontWeight: FontWeight.w600),
              textAlign: TextAlign.center,
              decoration: const InputDecoration(labelText: 'Activation code', counterText: ''),
              validator: (v) => (v == null || v.length != 6) ? 'Enter the 6-digit code' : null,
            ),
            if (_needsPassword) ...[
              const SizedBox(height: 14),
              TextFormField(
                controller: _pwCtrl,
                enabled: !_busy,
                obscureText: true,
                decoration: const InputDecoration(labelText: 'New password', prefixIcon: Icon(Icons.lock_outline)),
                validator: (v) => (v == null || v.length < 8) ? 'At least 8 characters' : null,
              ),
            ],
            const SizedBox(height: 22),
            FilledButton(
              onPressed: _busy ? null : _submit,
              child: _busy
                  ? const SizedBox(height: 20, width: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                  : const Text('Verify and sign in'),
            ),
          ],
        ),
      ),
    );
  }
}
