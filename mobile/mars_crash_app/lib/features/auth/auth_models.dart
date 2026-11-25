class AuthUser {
  const AuthUser({
    required this.id,
    required this.idNumber,
    required this.email,
    required this.firstName,
    required this.lastName,
    required this.initials,
    required this.roles,
  });

  final String id;
  final String idNumber;
  final String email;
  final String firstName;
  final String lastName;
  final String initials;
  final List<String> roles;

  String get displayName => '$firstName $lastName'.trim();
  bool get isOfficer => roles.any((r) => r == 'Officer' || r == 'DistrictAdmin' || r == 'NationalAdmin');

  factory AuthUser.fromJson(Map<String, dynamic> j) => AuthUser(
        id: j['id']?.toString() ?? '',
        idNumber: j['idNumber'] as String? ?? '',
        email: j['email'] as String? ?? '',
        firstName: j['firstName'] as String? ?? '',
        lastName: j['lastName'] as String? ?? '',
        initials: j['initials'] as String? ?? '',
        roles: (j['roles'] as List? ?? const []).map((r) => r.toString()).toList(),
      );
}

/// Response of /login, /verify-otp and /refresh.
class AuthSession {
  const AuthSession({required this.accessToken, required this.refreshToken, required this.user});

  final String accessToken;
  final String refreshToken;
  final AuthUser user;

  factory AuthSession.fromJson(Map<String, dynamic> j) => AuthSession(
        accessToken: j['accessToken'] as String,
        refreshToken: j['refreshToken'] as String,
        user: AuthUser.fromJson(j['user'] as Map<String, dynamic>),
      );
}

/// Step 1 of sign-in: the password was right and a one-time PIN was sent. No session exists yet.
class LoginChallenge {
  const LoginChallenge({
    required this.challengeId,
    required this.channel,
    required this.destination,
    required this.expiresAt,
    required this.resendAfterSeconds,
    required this.canUseSms,
  });

  final String challengeId;
  final String channel; // Email | Sms
  final String destination; // masked, e.g. a•••n@example.org
  final DateTime expiresAt;
  final int resendAfterSeconds;
  final bool canUseSms;

  bool get bySms => channel.toLowerCase() == 'sms';

  factory LoginChallenge.fromJson(Map<String, dynamic> j) => LoginChallenge(
        challengeId: j['challengeId'].toString(),
        channel: j['channel']?.toString() ?? 'Email',
        destination: j['destination'] as String? ?? '',
        expiresAt: DateTime.tryParse(j['expiresAtUtc']?.toString() ?? '')?.toLocal() ??
            DateTime.now().add(const Duration(minutes: 10)),
        resendAfterSeconds: (j['resendAfterSeconds'] as num?)?.toInt() ?? 30,
        canUseSms: j['canUseSms'] as bool? ?? false,
      );
}
