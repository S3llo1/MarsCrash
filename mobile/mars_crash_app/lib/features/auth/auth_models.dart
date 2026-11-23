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
