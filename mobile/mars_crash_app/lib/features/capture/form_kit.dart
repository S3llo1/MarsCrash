import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import '../../core/theme.dart';

/// Shared building blocks for the CR1 section forms on mobile.

class CodeOption {
  const CodeOption(this.code, this.label);
  final String code;
  final String label;
}

/// Scrollable section body with a heading and a fixed save bar.
class SectionScaffold extends StatelessWidget {
  const SectionScaffold({
    super.key,
    required this.letter,
    required this.title,
    required this.children,
    required this.editable,
    required this.saving,
    required this.onSave,
    this.saveLabel,
  });
  final String letter;
  final String title;
  final List<Widget> children;
  final bool editable;
  final bool saving;
  final VoidCallback onSave;
  final String? saveLabel;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Expanded(
          child: AbsorbPointer(
            absorbing: !editable,
            child: ListView(
              padding: const EdgeInsets.fromLTRB(20, 18, 20, 28),
              children: [
                Text('SECTION $letter',
                    style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w700, letterSpacing: 1, color: CrColors.muted)),
                Text(title, style: const TextStyle(fontSize: 22, fontWeight: FontWeight.w700)),
                const SizedBox(height: 16),
                ...children,
              ],
            ),
          ),
        ),
        if (editable)
          Container(
            decoration: const BoxDecoration(
              color: Colors.white,
              border: Border(top: BorderSide(color: CrColors.divider)),
            ),
            child: SafeArea(
              top: false,
              child: Padding(
                padding: const EdgeInsets.fromLTRB(20, 12, 20, 12),
                child: FilledButton(
                  onPressed: saving ? null : onSave,
                  child: saving
                      ? const SizedBox(width: 22, height: 22, child: CircularProgressIndicator(strokeWidth: 2.4, color: Colors.white))
                      : Text(saveLabel ?? 'Save section $letter'),
                ),
              ),
            ),
          ),
      ],
    );
  }
}

/// White rounded card with a small caps heading.
class FormCard extends StatelessWidget {
  const FormCard({super.key, required this.title, required this.children, this.trailing});
  final String title;
  final List<Widget> children;
  final Widget? trailing;

  @override
  Widget build(BuildContext context) {
    return Container(
      margin: const EdgeInsets.only(bottom: 14),
      padding: const EdgeInsets.fromLTRB(16, 14, 16, 16),
      decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(20)),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(title.toUpperCase(),
                    style: const TextStyle(fontSize: 11, letterSpacing: 1.1, fontWeight: FontWeight.w700, color: CrColors.muted)),
              ),
              if (trailing != null) trailing!,
            ],
          ),
          const SizedBox(height: 12),
          for (var i = 0; i < children.length; i++) ...[
            if (i > 0) const SizedBox(height: 12),
            children[i],
          ],
        ],
      ),
    );
  }
}

/// Label + text field. Keyed by [fieldKey] so external value changes (hydration) refresh it.
class LabeledField extends StatelessWidget {
  const LabeledField({
    super.key,
    required this.label,
    required this.value,
    required this.onChanged,
    this.fieldKey,
    this.hint,
    this.numeric = false,
    this.upper = true,
    this.maxLength,
    this.maxLines = 1,
    this.code = false,
  });
  final String label;
  final String value;
  final ValueChanged<String> onChanged;
  final String? fieldKey;
  final String? hint;
  final bool numeric;
  final bool upper;
  final int? maxLength;
  final int maxLines;
  final bool code;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(label, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: CrColors.label)),
        const SizedBox(height: 6),
        TextFormField(
          key: fieldKey == null ? null : ValueKey(fieldKey),
          initialValue: value,
          keyboardType: numeric
              ? const TextInputType.numberWithOptions(decimal: true)
              : (maxLines > 1 ? TextInputType.multiline : TextInputType.text),
          textCapitalization: upper ? TextCapitalization.characters : TextCapitalization.sentences,
          inputFormatters: [
            if (numeric) FilteringTextInputFormatter.allow(RegExp(r'[0-9.]')),
            if (maxLength != null) LengthLimitingTextInputFormatter(maxLength),
          ],
          maxLines: maxLines,
          minLines: maxLines > 1 ? (maxLines < 3 ? maxLines : 3) : 1,
          style: code ? mono(size: 16, weight: FontWeight.w600) : null,
          decoration: InputDecoration(hintText: hint),
          onChanged: onChanged,
        ),
      ],
    );
  }
}

/// Two fields side by side.
class FieldRow extends StatelessWidget {
  const FieldRow({super.key, required this.left, required this.right});
  final Widget left;
  final Widget right;

  @override
  Widget build(BuildContext context) => Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [Expanded(child: left), const SizedBox(width: 10), Expanded(child: right)],
      );
}

/// Single-choice group shown as code-prefixed chips. Tap the selected one again to clear (unless [required]).
class OptionGroup extends StatelessWidget {
  const OptionGroup({
    super.key,
    required this.options,
    required this.value,
    required this.onChanged,
    this.label,
    this.required = false,
    this.showCodes = true,
  });
  final String? label;
  final List<CodeOption> options;
  final String? value;
  final ValueChanged<String?> onChanged;
  final bool required;
  final bool showCodes;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (label != null) ...[
          Text(label!, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: CrColors.label)),
          const SizedBox(height: 8),
        ],
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: [
            for (final o in options)
              OptionChip(
                code: showCodes ? o.code : null,
                label: o.label,
                selected: value == o.code,
                onTap: () => onChanged(value == o.code && !required ? null : o.code),
              ),
          ],
        ),
      ],
    );
  }
}

/// Multi-choice group (e.g. weather).
class MultiOptionGroup extends StatelessWidget {
  const MultiOptionGroup({super.key, required this.options, required this.values, required this.onToggle, this.label});
  final String? label;
  final List<CodeOption> options;
  final Set<String> values;
  final ValueChanged<String> onToggle;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (label != null) ...[
          Text(label!, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: CrColors.label)),
          const SizedBox(height: 8),
        ],
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: [
            for (final o in options)
              OptionChip(code: o.code, label: o.label, selected: values.contains(o.code), multi: true, onTap: () => onToggle(o.code)),
          ],
        ),
      ],
    );
  }
}

class OptionChip extends StatelessWidget {
  const OptionChip({super.key, required this.label, required this.selected, required this.onTap, this.code, this.multi = false});
  final String? code;
  final String label;
  final bool selected;
  final bool multi;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      button: true,
      selected: selected,
      child: Material(
        color: selected ? CrColors.accent : CrColors.field,
        borderRadius: BorderRadius.circular(12),
        child: InkWell(
          borderRadius: BorderRadius.circular(12),
          onTap: onTap,
          child: ConstrainedBox(
            constraints: const BoxConstraints(minHeight: 42),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 9),
              child: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  if (multi) ...[
                    Icon(selected ? Icons.check_box_rounded : Icons.check_box_outline_blank_rounded,
                        size: 18, color: selected ? Colors.white : CrColors.muted),
                    const SizedBox(width: 6),
                  ],
                  if (code != null) ...[
                    Text(code!,
                        style: mono(size: 12, weight: FontWeight.w700, color: selected ? CrColors.mint : CrColors.muted)),
                    const SizedBox(width: 6),
                  ],
                  Flexible(
                    child: Text(label,
                        style: TextStyle(
                          fontSize: 13,
                          fontWeight: FontWeight.w600,
                          color: selected ? Colors.white : CrColors.ink,
                        )),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Yes / No pair (nullable).
class YesNo extends StatelessWidget {
  const YesNo({super.key, required this.label, required this.value, required this.onChanged, this.yes = 'Yes', this.no = 'No'});
  final String label;
  final bool? value;
  final ValueChanged<bool?> onChanged;
  final String yes;
  final String no;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(label, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: CrColors.label)),
        const SizedBox(height: 8),
        Row(
          children: [
            Expanded(child: _Seg(text: yes, selected: value == true, onTap: () => onChanged(value == true ? null : true))),
            const SizedBox(width: 8),
            Expanded(child: _Seg(text: no, selected: value == false, onTap: () => onChanged(value == false ? null : false))),
          ],
        ),
      ],
    );
  }
}

class _Seg extends StatelessWidget {
  const _Seg({required this.text, required this.selected, required this.onTap});
  final String text;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Material(
        color: selected ? CrColors.accent : CrColors.field,
        borderRadius: BorderRadius.circular(12),
        child: InkWell(
          borderRadius: BorderRadius.circular(12),
          onTap: onTap,
          child: SizedBox(
            height: 46,
            child: Center(
              child: Text(text,
                  style: TextStyle(fontWeight: FontWeight.w700, color: selected ? Colors.white : CrColors.ink)),
            ),
          ),
        ),
      );
}

/// Tappable field that opens a picker (date/time).
class PickerField extends StatelessWidget {
  const PickerField({super.key, required this.label, required this.text, required this.icon, required this.onTap});
  final String label;
  final String text;
  final IconData icon;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(label, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: CrColors.label)),
        const SizedBox(height: 6),
        Material(
          color: CrColors.field,
          borderRadius: BorderRadius.circular(14),
          child: InkWell(
            borderRadius: BorderRadius.circular(14),
            onTap: onTap,
            child: SizedBox(
              height: 54,
              child: Padding(
                padding: const EdgeInsets.symmetric(horizontal: 14),
                child: Row(
                  children: [
                    Icon(icon, size: 20, color: CrColors.muted),
                    const SizedBox(width: 10),
                    Expanded(child: Text(text, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w600))),
                  ],
                ),
              ),
            ),
          ),
        ),
      ],
    );
  }
}

/// Small helpers for reading the raw report JSON.
String s(Object? v) => v == null ? '' : v.toString();
String? orNull(String v) => v.trim().isEmpty ? null : v.trim();
num? toNum(String v) => v.trim().isEmpty ? null : num.tryParse(v.trim());
int? toInt(String v) => v.trim().isEmpty ? null : int.tryParse(v.trim());

/// Paper-form character boxes: one box per character, like the CR1 and the web's cr-boxes.
/// A hidden text field takes the typing; the boxes show it. [groups] splits the boxes
/// (e.g. CAS 4/2/4) and the value is returned with [separator] between full groups.
class CrBoxes extends StatefulWidget {
  const CrBoxes({
    super.key,
    required this.label,
    required this.value,
    required this.onChanged,
    this.cells,
    this.groups,
    this.separator = '/',
    this.numeric = false,
  }) : assert(cells != null || groups != null);

  final String label;
  final String value;
  final ValueChanged<String> onChanged;
  final int? cells;
  final List<int>? groups;
  final String separator;
  final bool numeric;

  @override
  State<CrBoxes> createState() => _CrBoxesState();
}

class _CrBoxesState extends State<CrBoxes> {
  late final TextEditingController _ctrl;
  final _focus = FocusNode();

  List<int> get _groups => widget.groups ?? [widget.cells!];
  int get _total => _groups.fold(0, (a, b) => a + b);

  @override
  void initState() {
    super.initState();
    final raw = widget.groups == null ? widget.value : widget.value.replaceAll(widget.separator, '');
    _ctrl = TextEditingController(text: raw.toUpperCase().substring(0, raw.length.clamp(0, _total)));
    _focus.addListener(() => setState(() {}));
  }

  @override
  void dispose() {
    _ctrl.dispose();
    _focus.dispose();
    super.dispose();
  }

  /// "12345" with groups [4,2,4] -> "1234/5"
  String _withSeparators(String raw) {
    if (widget.groups == null) return raw;
    final out = StringBuffer();
    var i = 0;
    for (final g in _groups) {
      if (i >= raw.length) break;
      if (i > 0) out.write(widget.separator);
      out.write(raw.substring(i, (i + g).clamp(0, raw.length)));
      i += g;
    }
    return out.toString();
  }

  @override
  Widget build(BuildContext context) {
    final text = _ctrl.text;
    final active = _focus.hasFocus ? text.length.clamp(0, _total - 1) : -1;

    var index = 0;
    final cells = <Widget>[];
    for (var gi = 0; gi < _groups.length; gi++) {
      if (gi > 0) {
        cells.add(SizedBox(
          width: 14,
          height: 44,
          child: Center(
            child: Text(widget.separator, style: mono(size: 18, color: CrColors.muted)),
          ),
        ));
      }
      for (var k = 0; k < _groups[gi]; k++) {
        final i = index++;
        final ch = i < text.length ? text[i] : '';
        final isActive = i == active;
        cells.add(AnimatedContainer(
          duration: const Duration(milliseconds: 120),
          width: 30,
          height: 42,
          margin: const EdgeInsets.only(right: 4, bottom: 4),
          decoration: BoxDecoration(
            color: ch.isEmpty ? CrColors.field : Colors.white,
            borderRadius: BorderRadius.circular(8),
            border: Border.all(
              color: isActive ? CrColors.accent : (ch.isEmpty ? Colors.transparent : CrColors.stroke),
              width: isActive ? 2 : 1,
            ),
          ),
          alignment: Alignment.center,
          child: Text(ch, style: mono(size: 17)),
        ));
      }
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Row(
          children: [
            Expanded(
              child: Text(widget.label,
                  style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: CrColors.label)),
            ),
            Text('${text.length}/$_total', style: const TextStyle(fontSize: 11, color: CrColors.muted)),
          ],
        ),
        const SizedBox(height: 6),
        Semantics(
          textField: true,
          label: widget.label,
          value: _withSeparators(text),
          child: GestureDetector(
            behavior: HitTestBehavior.opaque,
            onTap: () {
              _focus.requestFocus();
              _ctrl.selection = TextSelection.collapsed(offset: _ctrl.text.length);
            },
            child: Stack(
              children: [
                Wrap(children: cells),
                // Invisible input on top: takes keyboard input, never shown.
                Positioned.fill(
                  child: Opacity(
                    opacity: 0,
                    child: IgnorePointer(
                      child: TextField(
                        controller: _ctrl,
                        focusNode: _focus,
                        showCursor: false,
                        enableInteractiveSelection: false,
                        autocorrect: false,
                        enableSuggestions: false,
                        keyboardType: widget.numeric ? TextInputType.number : TextInputType.visiblePassword,
                        textCapitalization: TextCapitalization.characters,
                        inputFormatters: [
                          FilteringTextInputFormatter.allow(widget.numeric ? RegExp(r'[0-9]') : RegExp(r'[A-Za-z0-9]')),
                          LengthLimitingTextInputFormatter(_total),
                          _Upper(),
                        ],
                        decoration: const InputDecoration(border: InputBorder.none, filled: false),
                        onChanged: (v) {
                          setState(() {});
                          widget.onChanged(_withSeparators(v));
                        },
                      ),
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
      ],
    );
  }
}

class _Upper extends TextInputFormatter {
  @override
  TextEditingValue formatEditUpdate(TextEditingValue oldValue, TextEditingValue newValue) =>
      newValue.copyWith(text: newValue.text.toUpperCase());
}
