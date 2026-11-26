import 'package:flutter_test/flutter_test.dart';
import 'package:mars_crash_app/features/auth/auth_models.dart';

/// The app must read the PIN challenge the API returns from POST /api/auth/login (two-step sign-in);
/// it used to expect tokens there, so sign-in broke.
void main() {
  test('reads the login challenge exactly as the API sends it', () {
    final c = LoginChallenge.fromJson({
      'status': 'OtpRequired',
      'challengeId': '3bb5961e-2deb-4843-afcc-7628b9ba86f9',
      'channel': 'Email',
      'destination': 'a•••t@example.org',
      'expiresAtUtc': '2026-11-25T17:55:33.5949571+00:00',
      'resendAfterSeconds': 30,
      'canUseSms': true,
    });

    expect(c.challengeId, '3bb5961e-2deb-4843-afcc-7628b9ba86f9');
    expect(c.bySms, isFalse);
    expect(c.destination, 'a•••t@example.org');
    expect(c.resendAfterSeconds, 30);
    expect(c.canUseSms, isTrue);
    expect(c.expiresAt.toUtc(), DateTime.utc(2026, 11, 25, 17, 55, 33, 594, 957));
  });

  test('falls back safely when optional fields are missing', () {
    final c = LoginChallenge.fromJson({'challengeId': 'x', 'channel': 'Sms'});
    expect(c.bySms, isTrue);
    expect(c.canUseSms, isFalse);
    expect(c.resendAfterSeconds, 30);
  });
}
