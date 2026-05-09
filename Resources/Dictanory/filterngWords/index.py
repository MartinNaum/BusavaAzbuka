import re
from pathlib import Path
from collections import Counter

MACEDONIAN_LETTERS = "АБВГДЃЕЖЗЅИЈКЛЉМНЊОПРСТЌУФХЦЧЏШ"
MACEDONIAN_PATTERN = re.compile(rf"^[{MACEDONIAN_LETTERS}]+$")

INPUT_FILE = "../dict_all.txt"
BLACKLIST_FILE = "../blacklist.txt"

OUTPUT_DIR = Path("../dictionary")


def load_blacklist():
    path = Path(BLACKLIST_FILE)

    if not path.exists():
        return set()

    return set(
        line.strip().upper()
        for line in path.read_text(encoding="utf-8").splitlines()
        if line.strip()
    )


def get_difficulty(word):
    length = len(word)

    if length == 3:
        return "easy"

    if 4 <= length < 5:
        return "medium"

    if 5 >= length <= 6:
        return "hard"
    return None


def clean_words():
    blacklist = load_blacklist()
    words = []

    with open(INPUT_FILE, "r", encoding="utf-8") as file:
        for line in file:
            word = line.strip().upper()

            if not word:
                continue

            if not MACEDONIAN_PATTERN.match(word):
                continue

            if len(word) < 3:
                continue

            if word in blacklist:
                continue

            words.append(word)

    counter = Counter(words)

    final_words = [word for word, count in counter.items() if count >= 1]

    return sorted(final_words)


def save_by_first_letter(words):
    for letter in MACEDONIAN_LETTERS:
        letter_dir = OUTPUT_DIR / f"{letter}_Letters"
        letter_dir.mkdir(parents=True, exist_ok=True)

        groups = {
            "easy": [],
            "medium": [],
            "hard": []
        }

        for word in words:
            if not word.startswith(letter):
                continue

            difficulty = get_difficulty(word)

            if difficulty:
                groups[difficulty].append(word)

        for difficulty, word_list in groups.items():
            file_path = letter_dir / f"dict_{letter}_letter_{difficulty}.txt"

            with open(file_path, "w", encoding="utf-8") as file:
                for word in word_list:
                    file.write(word + "\n")


def main():
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)

    words = clean_words()
    save_by_first_letter(words)

    print(f"Done. Total valid words: {len(words)}")
    print(f"Dictionary created in: {OUTPUT_DIR.resolve()}")


if __name__ == "__main__":
    main()