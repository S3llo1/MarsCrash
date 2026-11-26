import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/api_error.dart';
import 'auth_card.dart';
import 'auth_controller.dart';
import 'auth_models.dart';

/// Two-step sign-in, like the web: 1) ID number or email + password → the server sends a one-time PIN;
/// 2) the PIN starts the session. No tokens exist until step 2 succeeds.
class LoginScreen extends ConsumerStatefulWidget {
  const LoginScreen({super.key});

  @override
  ConsumerState<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends ConsumerState<LoginScreen> {
  final _formKey = GlobalKey<FormState>();
  final _idCtrl = TextEditingController();
  final _pwCtrl = TextEditingController();
  final _pinCtrl = TextEditingController();
  bool _busy = false;
  bool _showPassword = false;
  String? _error;
  String? _info;

  LoginChallenge? _challenge;
  int _resendIn = 0;
  Timer? _timer;

  @override
  void dispose() {
    _timer?.cancel();
    _idCtrl.dispose();
    _pwCtrl.dispose();
    _pinCtrl.dispose();
    super.dispose();
  }

  // ── Step 1 ──
  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    final id = _idCtrl.text.trim();
    setState(() {
      _busy = true;
      _error = null;
      _info = null;
    });
    try {
      final challenge = await ref.read(authProvider.notifier).login(id, _pwCtrl.text);
      if (!mounted) return;
      _startChallenge(challenge);
    } on ApiException catch (e) {
      if (!mounted) return;
      if (e.code == 'AccountPendingActivation') {
        context.push('/verify-otp?id=${Uri.encodeComponent(id)}');
      } else {
        setState(() => _error = e.statusCode == 401 ? 'Incorrect ID number/email or password.' : e.message);
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  // ── Step 2 ──
  Future<void> _verify() async {
    final c = _challenge;
    final pin = _pinCtrl.text.trim();
    if (c == null || pin.length != 6) {
      setState(() => _error = 'Enter the 6-digit PIN.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref.read(authProvider.notifier).verifyLogin(c.challengeId, pin);
      // Signed in: the router redirect opens the reports.
    } on ApiException catch (e) {
      if (!mounted) return;
      _pinCtrl.clear();
      if (e.code == 'ChallengeInvalid' || e.code == 'ChallengeExpired') {
        _backToCredentials(error: e.message);
      } else {
        setState(() => _error = e.message);
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _resend({String? channel}) async {
    final c = _challenge;
    if (c == null || _busy || (_resendIn > 0 && channel == null)) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final next = await ref.read(authProvider.notifier).resendLogin(c.challengeId, channel: channel);
      if (!mounted) return;
      _pinCtrl.clear();
      _startChallenge(next);
      setState(() => _info = 'A new PIN is on its way. The previous one no longer works.');
    } on ApiException catch (e) {
      if (!mounted) return;
      if (e.code == 'ChallengeExpired' || e.code == 'ChallengeInvalid') {
        _backToCredentials(error: e.message);
      } else {
        setState(() => _error = e.message);
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  void _startChallenge(LoginChallenge c) {
    _timer?.cancel();
    setState(() {
      _challenge = c;
      _resendIn = c.resendAfterSeconds;
    });
    _timer = Timer.periodic(const Duration(seconds: 1), (t) {
      if (!mounted) return t.cancel();
      setState(() => _resendIn = _resendIn > 0 ? _resendIn - 1 : 0);
      if (_resendIn == 0) t.cancel();
    });
  }

  void _backToCredentials({String? error}) {
    _timer?.cancel();
    setState(() {
      _challenge = null;
      _pinCtrl.clear();
      _pwCtrl.clear();
      _info = null;
      _error = error;
    });
  }

  @override
  Widget build(BuildContext context) {
    final c = _challenge;
    return c == null ? _credentials(context) : _pinStep(context, c);
  }

  Widget _credentials(BuildContext context) => AuthCard(
        title: 'Sign in',
        subtitle: 'Step 1 of 2 · Use your SA ID number or email address.',
        child: Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (_error != null) ErrorBanner(_error!),
              TextFormField(
                controller: _idCtrl,
                enabled: !_busy,
                keyboardType: TextInputType.emailAddress,
                textInputAction: TextInputAction.next,
                autofillHints: const [AutofillHints.username],
                decoration: const InputDecoration(labelText: 'ID number or email', prefixIcon: Icon(Icons.badge_outlined)),
                validator: (v) => (v == null || v.trim().isEmpty) ? 'Required' : null,
              ),
              const SizedBox(height: 14),
              TextFormField(
                controller: _pwCtrl,
                enabled: !_busy,
                obscureText: !_showPassword,
                textInputAction: TextInputAction.done,
                autofillHints: const [AutofillHints.password],
                onFieldSubmitted: (_) => _submit(),
                decoration: InputDecoration(
                  labelText: 'Password',
                  prefixIcon: const Icon(Icons.lock_outline),
                  suffixIcon: IconButton(
                    icon: Icon(_showPassword ? Icons.visibility_off : Icons.visibility),
                    tooltip: _showPassword ? 'Hide password' : 'Show password',
                    onPressed: () => setState(() => _showPassword = !_showPassword),
                  ),
                ),
                validator: (v) => (v == null || v.isEmpty) ? 'Required' : null,
              ),
              const SizedBox(height: 22),
              FilledButton(
                onPressed: _busy ? null : _submit,
                child: _busy ? const _Spinner() : const Text('Continue'),
              ),
              const SizedBox(height: 8),
              TextButton(
                onPressed: _busy ? null : () => context.push('/verify-otp?id=${Uri.encodeComponent(_idCtrl.text.trim())}'),
                child: const Text('I have an activation code'),
              ),
            ],
          ),
        ),
      );

  Widget _pinStep(BuildContext context, LoginChallenge c) => AuthCard(
        title: 'Enter your PIN',
        subtitle: 'Step 2 of 2 · We sent a 6-digit PIN to ${c.destination}${c.bySms ? ' by SMS' : ''}. It expires in 10 minutes.',
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (_error != null) ErrorBanner(_error!),
            if (_info != null && _error == null)
              Padding(
                padding: const EdgeInsets.only(bottom: 12),
                child: Text(_info!, style: TextStyle(color: Theme.of(context).colorScheme.primary)),
              ),
            TextField(
              controller: _pinCtrl,
              enabled: !_busy,
              autofocus: true,
              keyboardType: TextInputType.number,
              autofillHints: const [AutofillHints.oneTimeCode],
              inputFormatters: [FilteringTextInputFormatter.digitsOnly, LengthLimitingTextInputFormatter(6)],
              textAlign: TextAlign.center,
              style: const TextStyle(fontSize: 24, letterSpacing: 10, fontWeight: FontWeight.w600),
              decoration: const InputDecoration(labelText: '6-digit PIN', counterText: ''),
              onChanged: (v) {
                if (v.length == 6 && !_busy) _verify();
              },
              onSubmitted: (_) => _verify(),
            ),
            const SizedBox(height: 22),
            FilledButton(
              onPressed: _busy ? null : _verify,
              child: _busy ? const _Spinner() : const Text('Sign in'),
            ),
            const SizedBox(height: 8),
            Wrap(
              alignment: WrapAlignment.center,
              spacing: 4,
              children: [
                TextButton.icon(
                  onPressed: _busy || _resendIn > 0 ? null : () => _resend(),
                  icon: const Icon(Icons.refresh, size: 18),
                  label: Text(_resendIn > 0 ? 'Send a new PIN in ${_resendIn}s' : 'Send a new PIN'),
                ),
                if (c.canUseSms && !c.bySms)
                  TextButton.icon(
                    onPressed: _busy ? null : () => _resend(channel: 'Sms'),
                    icon: const Icon(Icons.sms_outlined, size: 18),
                    label: const Text('Send by SMS'),
                  ),
                if (c.bySms)
                  TextButton.icon(
                    onPressed: _busy ? null : () => _resend(channel: 'Email'),
                    icon: const Icon(Icons.email_outlined, size: 18),
                    label: const Text('Send by email'),
                  ),
              ],
            ),
            TextButton(
              onPressed: _busy ? null : () => _backToCredentials(),
              child: const Text('Use a different account'),
            ),
          ],
        ),
      );
}

class _Spinner extends StatelessWidget {
  const _Spinner();
  @override
  Widget build(BuildContext context) =>
      const SizedBox(height: 20, width: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white));
}
